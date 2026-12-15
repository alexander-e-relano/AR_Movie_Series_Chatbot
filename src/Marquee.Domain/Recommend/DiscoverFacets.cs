using Marquee.Domain.Catalog;

namespace Marquee.Domain.Recommend;

public readonly record struct LanguageChoices(IReadOnlyList<string> Groups, IReadOnlyList<string> Names);

public static class DiscoverFacets
{
    public static readonly string[] RatingCandidates =
    [
        "G", "PG", "PG-13", "R", "NC-17", "NR",
        "TV-Y", "TV-Y7", "TV-G", "TV-PG", "TV-14", "TV-MA"
    ];

    public static IReadOnlyList<string> Kinds(IRecommendationEngine engine, RecommendationQuery basis, string? selected)
    {
        var available = new List<string>();
        if (Has(engine, basis with { Kind = TitleKind.Movie }))
        {
            available.Add("movie");
        }

        if (Has(engine, basis with { Kind = TitleKind.Series }))
        {
            available.Add("series");
        }

        return Keep(available, selected);
    }

    public static IReadOnlyList<string> Genres(IRecommendationEngine engine, RecommendationQuery basis, string? selected)
    {
        var available = engine.Browse(basis with { Genres = [] })
            .SelectMany(entry => entry.Genres)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(genre => genre, StringComparer.OrdinalIgnoreCase)
            .ToList();
        return Keep(available, selected);
    }

    public static IReadOnlyList<string> Moods(IRecommendationEngine engine, RecommendationQuery basis, string? selected)
    {
        var available = new List<string>();
        foreach (var mood in MoodMap.All)
        {
            if (Has(engine, basis with { Mood = mood.Id }))
            {
                available.Add(mood.Id);
            }
        }

        return Keep(available, selected);
    }

    public static IReadOnlyList<string> Decades(IRecommendationEngine engine, RecommendationQuery basis, string? selected)
    {
        var available = engine.Browse(basis with { DecadeStart = null })
            .Select(entry => entry.Year / 10 * 10)
            .Where(decade => decade >= 1880)
            .Distinct()
            .OrderBy(decade => decade)
            .Select(decade => decade.ToString())
            .ToList();
        return Keep(available, selected);
    }

    public static IReadOnlyList<string> Runtimes(IRecommendationEngine engine, RecommendationQuery basis, string? selected)
    {
        var cleared = basis with { Runtime = null };
        var available = new List<string>();
        foreach (var (value, band) in new (string Value, RuntimeBand Band)[]
        {
            ("short", RuntimeBand.Short),
            ("medium", RuntimeBand.Medium),
            ("long", RuntimeBand.Long)
        })
        {
            if (Has(engine, cleared with { Runtime = band }))
            {
                available.Add(value);
            }
        }

        return Keep(available, selected);
    }

    public static IReadOnlyList<string> Ratings(IRecommendationEngine engine, RecommendationQuery basis, bool adultToggle, string? selected)
    {
        var cleared = basis with { Rating = null, IncludeAdult = adultToggle };
        var available = new List<string>();
        foreach (var rating in RatingCandidates)
        {
            var query = cleared with
            {
                Rating = rating,
                IncludeAdult = adultToggle || ContentRatings.IsAdult(rating)
            };
            if (Has(engine, query))
            {
                available.Add(rating);
            }
        }

        return Keep(available, selected);
    }

    public static LanguageChoices LanguageOptions(IRecommendationEngine engine, RecommendationQuery basis, string? selected)
    {
        var pool = engine.Browse(basis with { Language = null });
        var groups = new List<string>();
        if (pool.Any(Languages.IsEnglish))
        {
            groups.Add(Languages.English);
        }

        if (pool.Any(Languages.IsInternational))
        {
            groups.Add(Languages.International);
        }

        var names = pool.SelectMany(Languages.Of)
            .Select(Languages.Canonical)
            .Where(name => !name.Equals(Languages.English, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Where(name => Has(engine, basis with { Language = name }))
            .ToList();
        var selectedName = string.IsNullOrWhiteSpace(selected) ? null : Languages.Canonical(selected);
        if (selectedName is not null
            && !selectedName.Equals(Languages.English, StringComparison.OrdinalIgnoreCase)
            && !selectedName.Equals(Languages.International, StringComparison.OrdinalIgnoreCase)
            && !names.Contains(selectedName, StringComparer.OrdinalIgnoreCase))
        {
            names.Add(selectedName);
        }

        if (selectedName is not null
            && (selectedName.Equals(Languages.English, StringComparison.OrdinalIgnoreCase) || selectedName.Equals(Languages.International, StringComparison.OrdinalIgnoreCase))
            && !groups.Contains(selectedName, StringComparer.OrdinalIgnoreCase))
        {
            groups.Add(selectedName);
        }

        return new LanguageChoices(groups, names);
    }

    public static IReadOnlyList<string> Keep(IReadOnlyList<string> available, string? selected)
    {
        if (string.IsNullOrWhiteSpace(selected) || available.Contains(selected, StringComparer.OrdinalIgnoreCase))
        {
            return available;
        }

        return available.Append(selected).ToArray();
    }

    private static bool Has(IRecommendationEngine engine, RecommendationQuery query) =>
        engine.Browse(query).Count > 0;
}
