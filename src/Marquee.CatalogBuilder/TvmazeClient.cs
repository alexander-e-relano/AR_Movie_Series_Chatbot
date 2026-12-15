using System.Text.Json;
using System.Text.RegularExpressions;
using Marquee.Domain.Catalog;

namespace Marquee.CatalogBuilder;

internal sealed partial class TvmazeClient(CachedHttp http)
{
    public async Task<MazeShow?> FindAsync(SeedTitle seed, CancellationToken cancellationToken)
    {
        var query = SearchQuery(seed);
        var json = await http.GetAsync(
            "https://api.tvmaze.com/search/shows?q=" + Uri.EscapeDataString(query),
            delayMs: 550,
            cancellationToken);
        if (json is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(json);
        MazeShow? best = null;
        var bestScore = 0d;
        foreach (var hit in document.RootElement.EnumerateArray())
        {
            if (!hit.TryGetProperty("show", out var show))
            {
                continue;
            }

            var parsed = Parse(show);
            if (parsed is null)
            {
                continue;
            }

            var score = Closeness(query, parsed.Name);
            var wanted = seed.CommonName ?? seed.WikipediaTitle;
            score = Math.Max(score, Closeness(wanted, parsed.Name));
            if (score > bestScore)
            {
                best = parsed;
                bestScore = score;
            }
        }

        return bestScore >= 0.67 ? best : null;
    }

    public async Task<int?> SeasonCountAsync(int showId, CancellationToken cancellationToken)
    {
        var json = await http.GetAsync($"https://api.tvmaze.com/shows/{showId}/seasons", delayMs: 550, cancellationToken);
        if (json is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(json);
        var count = document.RootElement.GetArrayLength();
        return count is >= 1 and <= 80 ? count : null;
    }

    private static MazeShow? Parse(JsonElement show)
    {
        if (!show.TryGetProperty("id", out var idElement) || !show.TryGetProperty("name", out var nameElement))
        {
            return null;
        }

        var name = nameElement.GetString();
        var url = show.TryGetProperty("url", out var urlElement) ? urlElement.GetString() : null;
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        int? year = null;
        if (show.TryGetProperty("premiered", out var premiered)
            && premiered.ValueKind == JsonValueKind.String
            && premiered.GetString() is { Length: >= 4 } date
            && int.TryParse(date.AsSpan(0, 4), out var parsedYear))
        {
            year = parsedYear;
        }

        int? runtime = null;
        if (show.TryGetProperty("runtime", out var runtimeElement)
            && runtimeElement.ValueKind == JsonValueKind.Number
            && runtimeElement.TryGetInt32(out var minutes))
        {
            runtime = minutes;
        }
        string? image = null;
        if (show.TryGetProperty("image", out var imageElement) && imageElement.ValueKind == JsonValueKind.Object)
        {
            image = imageElement.TryGetProperty("original", out var original) ? original.GetString() : null;
            image ??= imageElement.TryGetProperty("medium", out var medium) ? medium.GetString() : null;
            if (image is null || !image.StartsWith("https://", StringComparison.Ordinal) || !image.Contains("tvmaze.com", StringComparison.OrdinalIgnoreCase))
            {
                image = null;
            }
        }

        var genres = show.TryGetProperty("genres", out var genreElement)
            ? genreElement.EnumerateArray().Select(genre => genre.GetString() ?? "").Where(genre => genre.Length > 0).ToArray()
            : [];
        var summary = show.TryGetProperty("summary", out var summaryElement) ? summaryElement.GetString() : null;
        var language = show.TryGetProperty("language", out var languageElement) && languageElement.ValueKind == JsonValueKind.String
            ? languageElement.GetString()
            : null;
        return new MazeShow(idElement.GetInt32(), name, year, runtime, null, genres, summary, image, url, language);
    }

    private static string SearchQuery(SeedTitle seed)
    {
        var name = Parenthetical().Replace(seed.CommonName ?? seed.WikipediaTitle, " ");
        if (seed.WikipediaTitle.Contains("British", StringComparison.OrdinalIgnoreCase)
            || (seed.CommonName?.Contains("UK", StringComparison.OrdinalIgnoreCase) ?? false))
        {
            name += " UK";
        }

        return Space().Replace(name, " ").Trim();
    }

    private static double Closeness(string left, string right)
    {
        var a = TitleSearch.Key(left).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var b = TitleSearch.Key(right).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (a.Length == 0 || b.Length == 0)
        {
            return 0;
        }

        if (Conflicts(a, b))
        {
            return 0;
        }

        var intersection = a.Intersect(b, StringComparer.Ordinal).Count();
        var union = a.Union(b, StringComparer.Ordinal).Count();
        return union == 0 ? 0 : (double)intersection / union;
    }

    private static bool Conflicts(string[] left, string[] right)
    {
        var a = left.ToHashSet(StringComparer.Ordinal);
        var b = right.ToHashSet(StringComparer.Ordinal);
        var uk = a.Contains("uk") || a.Contains("british");
        var us = a.Contains("american") || a.Contains("us");
        var otherUk = b.Contains("uk") || b.Contains("british");
        var otherUs = b.Contains("american") || b.Contains("us");
        return (uk && otherUs) || (us && otherUk);
    }

    [GeneratedRegex(@"\([^)]*\)")]
    private static partial Regex Parenthetical();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();
}
