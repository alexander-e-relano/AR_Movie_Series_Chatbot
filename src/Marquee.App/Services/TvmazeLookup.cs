using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Marquee.Domain.Catalog;

namespace Marquee.App.Services;

public sealed partial class TvmazeLookup
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(8) };

    public Task<TitleEntry?> FindAsync(string query, CancellationToken cancellationToken = default) =>
        SearchAsync("https://api.tvmaze.com/search/shows?q=" + Uri.EscapeDataString(query), cancellationToken);

    public async Task<TitleEntry?> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var json = await _http.GetStringAsync($"https://api.tvmaze.com/shows/{id}", cancellationToken);
            using var document = JsonDocument.Parse(json);
            var show = Map(document.RootElement);
            if (show is null)
            {
                return null;
            }

            var seasonsJson = await _http.GetStringAsync($"https://api.tvmaze.com/shows/{id}/seasons", cancellationToken);
            using var seasons = JsonDocument.Parse(seasonsJson);
            var count = seasons.RootElement.GetArrayLength();
            return show with { SeasonCount = count is >= 1 and <= 80 ? count : show.SeasonCount };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }
    }

    private async Task<TitleEntry?> SearchAsync(string url, CancellationToken cancellationToken)
    {
        try
        {
            var json = await _http.GetStringAsync(url, cancellationToken);
            using var document = JsonDocument.Parse(json);
            foreach (var hit in document.RootElement.EnumerateArray())
            {
                if (hit.TryGetProperty("show", out var show))
                {
                    var mapped = Map(show);
                    if (mapped is not null)
                    {
                        return mapped;
                    }
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return null;
        }

        return null;
    }

    private static TitleEntry? Map(JsonElement show)
    {
        if (!show.TryGetProperty("id", out var idElement) || !show.TryGetProperty("name", out var nameElement))
        {
            return null;
        }

        var name = nameElement.GetString();
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var year = 0;
        if (show.TryGetProperty("premiered", out var premiered) && premiered.GetString() is { Length: >= 4 } date)
        {
            _ = int.TryParse(date.AsSpan(0, 4), out year);
        }

        int? runtime = show.TryGetProperty("runtime", out var runtimeElement) && runtimeElement.TryGetInt32(out var minutes)
            ? minutes
            : null;
        var genres = show.TryGetProperty("genres", out var genreElement)
            ? genreElement.EnumerateArray()
                .SelectMany(genre => GenreMap.FromLabel(genre.GetString()))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(5)
                .ToArray()
            : [];
        if (genres.Length == 0)
        {
            genres = ["Drama"];
        }

        string? poster = null;
        if (show.TryGetProperty("image", out var image) && image.ValueKind == JsonValueKind.Object)
        {
            poster = image.TryGetProperty("original", out var original) ? original.GetString() : null;
            if (poster is null || !poster.Contains("tvmaze.com", StringComparison.OrdinalIgnoreCase))
            {
                poster = null;
            }
        }

        var summary = show.TryGetProperty("summary", out var summaryElement) ? summaryElement.GetString() : null;
        var (safe, _) = SpoilerGuard.Partition(Strip(summary));
        if (safe.Length < 40)
        {
            safe = "I don't have a spoiler-safe summary from TVmaze for this one.";
        }

        return new TitleEntry
        {
            Id = "tvmaze-" + idElement.GetInt32(),
            Title = name,
            Kind = TitleKind.Series,
            Year = year >= 1888 ? year : 0,
            Genres = genres,
            RuntimeMinutes = runtime,
            Synopsis = safe,
            People = [],
            PosterUrl = poster,
            Trivia = [],
            TvmazeUrl = show.TryGetProperty("url", out var url) ? url.GetString() : null,
            SynopsisFromWikipedia = false
        };
    }

    private static string Strip(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return "";
        }

        return WebUtility.HtmlDecode(Tags().Replace(html, " "));
    }

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();
}
