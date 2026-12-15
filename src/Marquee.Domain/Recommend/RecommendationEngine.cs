using Marquee.Domain.Catalog;

namespace Marquee.Domain.Recommend;

public sealed class RecommendationEngine(ITitleCatalog catalog, SimilarityRanker ranker) : IRecommendationEngine
{
    public RecommendationResult Recommend(RecommendationQuery query, int count = 4)
    {
        var titles = Order(Filter(catalog.All, query), query).Take(count).ToArray();
        return new RecommendationResult(titles, AdultTitlesWereHidden(query));
    }

    public IReadOnlyList<TitleEntry> Browse(RecommendationQuery query) =>
        Order(Filter(catalog.All, query), query).ToArray();

    public IReadOnlyList<TitleEntry> MoreLike(TitleEntry seed, RecommendationQuery? constraints, int count = 4)
    {
        var pool = catalog.All.Where(entry => !string.Equals(entry.Id, seed.Id, StringComparison.OrdinalIgnoreCase));
        var includeAdult = constraints?.IncludeAdult == true || ContentRatings.IsAdult(seed.ContentRating);
        var effective = (constraints ?? new RecommendationQuery()) with { IncludeAdult = includeAdult };
        pool = Filter(pool, effective);

        return ranker.Rank(seed, pool, includeAdult, count);
    }

    private bool AdultTitlesWereHidden(RecommendationQuery query)
    {
        if (query.IncludeAdult)
        {
            return false;
        }

        var widened = query with { IncludeAdult = true };
        return Filter(catalog.All, widened).Any(entry => ContentRatings.IsAdult(entry.ContentRating));
    }

    private static IEnumerable<TitleEntry> Filter(IEnumerable<TitleEntry> source, RecommendationQuery query)
    {
        var desired = DesiredGenres(query);
        var text = string.IsNullOrWhiteSpace(query.Text) ? null : TitleSearch.Key(query.Text);
        var includeAdult = query.IncludeAdult || ContentRatings.IsAdult(query.Rating);
        foreach (var entry in source)
        {
            if (!includeAdult && ContentRatings.IsAdult(entry.ContentRating))
            {
                continue;
            }

            if (query.ExcludeIds.Contains(entry.Id, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (query.Kind is TitleKind kind && entry.Kind != kind)
            {
                continue;
            }

            if (query.Year is int year && entry.Year != year)
            {
                continue;
            }

            if (query.DecadeStart is int decade && (entry.Year < decade || entry.Year > decade + 9))
            {
                continue;
            }

            if (query.Runtime is RuntimeBand band && !RuntimeRules.Matches(entry, band))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(query.Rating) && !ContentRatings.Matches(entry.ContentRating, query.Rating))
            {
                continue;
            }

            if (!Languages.Matches(entry, query.Language))
            {
                continue;
            }

            if (text is not null && !MatchesText(entry, text))
            {
                continue;
            }

            if (desired.Count > 0 && entry.Genres.Count(desired.Contains) == 0)
            {
                continue;
            }

            yield return entry;
        }
    }

    private static bool MatchesText(TitleEntry entry, string text)
    {
        if (TitleSearch.Key(entry.Title).Contains(text, StringComparison.Ordinal))
        {
            return true;
        }

        return entry.Aliases.Any(alias => TitleSearch.Key(alias).Contains(text, StringComparison.Ordinal));
    }

    private static IEnumerable<TitleEntry> Order(IEnumerable<TitleEntry> source, RecommendationQuery query)
    {
        var titles = source.ToArray();
        return query.Sort switch
        {
            "title" => titles.OrderBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase),
            "year-desc" => titles.OrderByDescending(entry => entry.Year).ThenBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase),
            "year-asc" => titles.OrderBy(entry => entry.Year).ThenBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase),
            "runtime" => titles.OrderByDescending(entry => entry.RuntimeMinutes ?? 0).ThenBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase),
            "rating" => titles.OrderByDescending(entry => ContentRatings.Rank(entry.ContentRating)).ThenBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase),
            _ => DefaultOrder(titles, query)
        };
    }

    private static IEnumerable<TitleEntry> DefaultOrder(IReadOnlyList<TitleEntry> source, RecommendationQuery query)
    {
        var desired = DesiredGenres(query);
        return source
            .Select(entry => (entry, hits: desired.Count == 0 ? 0 : entry.Genres.Count(desired.Contains)))
            .OrderByDescending(pair => pair.hits)
            .ThenByDescending(pair => pair.entry.Notability)
            .ThenBy(pair => pair.entry.Title, StringComparer.Ordinal)
            .Select(pair => pair.entry);
    }

    private static HashSet<string> DesiredGenres(RecommendationQuery query)
    {
        var desired = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var genre in query.Genres)
        {
            desired.Add(genre);
        }

        foreach (var genre in MoodMap.GenresFor(query.Mood))
        {
            desired.Add(genre);
        }

        return desired;
    }
}
