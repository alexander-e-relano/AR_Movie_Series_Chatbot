using Marquee.Domain.Recommend;

namespace Marquee.Domain.Catalog;

public sealed record DiscoverState
{
    public string Type { get; init; } = "";

    public string Genre { get; init; } = "";

    public string Mood { get; init; } = "";

    public string Decade { get; init; } = "";

    public string Runtime { get; init; } = "";

    public string Rating { get; init; } = "";

    public string Language { get; init; } = "";

    public string Sort { get; init; } = "";

    public string Query { get; init; } = "";

    public bool? Adult { get; init; }
}

public static class DiscoverQuery
{
    private static readonly HashSet<string> Sorts = new(StringComparer.OrdinalIgnoreCase)
    {
        "title", "year-desc", "year-asc", "runtime", "rating"
    };

    private static readonly HashSet<string> Runtimes = new(StringComparer.OrdinalIgnoreCase)
    {
        "short", "medium", "long"
    };

    public static DiscoverState Parse(string? query, IEnumerable<string>? genres = null, IEnumerable<string>? languages = null)
    {
        var values = Read(query);
        var genre = Pick(values, "genre");
        var language = Pick(values, "lang") ?? Pick(values, "language");
        return new DiscoverState
        {
            Type = NormalizeType(Pick(values, "type")),
            Genre = Canonical(genre, genres),
            Mood = MoodMap.All.Any(mood => mood.Id.Equals(Pick(values, "mood"), StringComparison.OrdinalIgnoreCase))
                ? MoodMap.All.First(mood => mood.Id.Equals(Pick(values, "mood"), StringComparison.OrdinalIgnoreCase)).Id
                : "",
            Decade = NormalizeDecade(Pick(values, "decade")),
            Runtime = Runtimes.Contains(Pick(values, "runtime") ?? "") ? Pick(values, "runtime")!.ToLowerInvariant() : "",
            Rating = ContentRatings.Canonical(Pick(values, "rating")) ?? "",
            Language = CanonicalLanguage(language, languages),
            Sort = Sorts.Contains(Pick(values, "sort") ?? "") ? Pick(values, "sort")!.ToLowerInvariant() : "",
            Query = (Pick(values, "q") ?? Pick(values, "search") ?? "").Trim(),
            Adult = ParseAdult(Pick(values, "adult"))
        };
    }

    public static string Format(DiscoverState state)
    {
        var parts = new List<string>();
        Add(parts, "type", state.Type.Equals("movie", StringComparison.OrdinalIgnoreCase) ? "Movie" : state.Type.Equals("series", StringComparison.OrdinalIgnoreCase) ? "Series" : "");
        Add(parts, "genre", state.Genre);
        Add(parts, "mood", state.Mood);
        Add(parts, "decade", state.Decade);
        Add(parts, "runtime", state.Runtime);
        Add(parts, "rating", state.Rating);
        Add(parts, "lang", state.Language);
        Add(parts, "sort", state.Sort);
        Add(parts, "q", state.Query);
        if (state.Adult == true)
        {
            parts.Add("adult=1");
        }

        return parts.Count == 0 ? "" : "?" + string.Join("&", parts);
    }

    private static void Add(List<string> parts, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parts.Add(key + "=" + Uri.EscapeDataString(value.Trim()));
        }
    }

    private static Dictionary<string, string> Read(string? query)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(query))
        {
            return values;
        }

        var text = query.StartsWith('?') ? query[1..] : query;
        foreach (var piece in text.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var split = piece.Split('=', 2);
            var key = Uri.UnescapeDataString(split[0].Replace('+', ' ')).Trim();
            if (key.Length == 0 || values.ContainsKey(key))
            {
                continue;
            }

            var value = split.Length == 2 ? Uri.UnescapeDataString(split[1].Replace('+', ' ')) : "";
            values[key] = value.Trim();
        }

        return values;
    }

    private static string? Pick(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) ? value : null;

    private static string NormalizeType(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "movie" or "movies" or "film" => "movie",
        "series" or "show" or "tv" => "series",
        _ => ""
    };

    private static string NormalizeDecade(string? value) =>
        int.TryParse(value, out var decade) && decade is >= 1880 and <= 2020 && decade % 10 == 0
            ? decade.ToString()
            : "";

    private static string Canonical(string? value, IEnumerable<string>? allowed)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        if (allowed is null)
        {
            return value.Trim();
        }

        return allowed.FirstOrDefault(item => item.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "";
    }

    private static string CanonicalLanguage(string? value, IEnumerable<string>? allowed)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        if (value.Equals(Languages.English, StringComparison.OrdinalIgnoreCase))
        {
            return Languages.English;
        }

        if (value.Equals(Languages.International, StringComparison.OrdinalIgnoreCase))
        {
            return Languages.International;
        }

        var canonical = Languages.Canonical(value.Trim());
        if (allowed is null)
        {
            return canonical;
        }

        return allowed.FirstOrDefault(item => item.Equals(canonical, StringComparison.OrdinalIgnoreCase) || item.Equals(value.Trim(), StringComparison.OrdinalIgnoreCase)) ?? "";
    }

    private static bool? ParseAdult(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        "1" or "true" or "yes" => true,
        "0" or "false" or "no" => false,
        _ => null
    };
}
