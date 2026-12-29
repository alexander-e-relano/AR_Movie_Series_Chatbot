using Marquee.Domain.Catalog;

namespace Marquee.Domain.Recommend;

public static class SimilarTitles
{
    public static IReadOnlyList<TitleEntry> For(
        TitleEntry seed,
        IEnumerable<TitleEntry> catalog,
        bool includeAdult,
        int count = 3)
    {
        return catalog
            .Where(candidate => !candidate.Id.Equals(seed.Id, StringComparison.OrdinalIgnoreCase))
            .Where(candidate => includeAdult || !ContentRatings.IsAdult(candidate.ContentRating))
            .Select(candidate => (candidate, score: Score(seed, candidate)))
            .OrderByDescending(pair => pair.score)
            .ThenByDescending(pair => pair.candidate.Notability)
            .ThenBy(pair => pair.candidate.Title, StringComparer.Ordinal)
            .ThenBy(pair => pair.candidate.Id, StringComparer.Ordinal)
            .Take(count)
            .Select(pair => pair.candidate)
            .ToArray();
    }

    public static IReadOnlyList<string> MoodsFor(TitleEntry entry) =>
        MoodMap.All
            .Where(mood => mood.Genres.Length > 0
                && entry.Genres.Contains(mood.Genres[0], StringComparer.OrdinalIgnoreCase))
            .Select(mood => mood.Label)
            .Take(4)
            .ToArray();

    public static double Score(TitleEntry left, TitleEntry right)
    {
        var genres = Overlap(left.Genres, right.Genres);
        var moods = Overlap(MoodsFor(left), MoodsFor(right));
        var era = 1d - (Math.Min(Math.Abs(left.Year - right.Year), 40) / 40d);
        var type = left.Kind == right.Kind ? 1d : 0d;
        return (0.45d * genres) + (0.25d * moods) + (0.20d * era) + (0.10d * type);
    }

    private static double Overlap(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        var a = left.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var b = right.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (a.Count == 0 || b.Count == 0)
        {
            return 0;
        }

        var shared = a.Count(b.Contains);
        var union = a.Union(b, StringComparer.OrdinalIgnoreCase).Count();
        return union == 0 ? 0 : (double)shared / union;
    }
}
