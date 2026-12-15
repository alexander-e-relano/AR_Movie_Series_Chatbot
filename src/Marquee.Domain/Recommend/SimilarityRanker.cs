using Marquee.Domain.Catalog;

namespace Marquee.Domain.Recommend;

public sealed class SimilarityRanker
{
    public IReadOnlyList<TitleEntry> Rank(
        TitleEntry seed,
        IEnumerable<TitleEntry> candidates,
        bool includeAdult,
        int count)
    {
        return candidates
            .Where(candidate => !string.Equals(candidate.Id, seed.Id, StringComparison.OrdinalIgnoreCase))
            .Where(candidate => includeAdult || !ContentRatings.IsAdult(candidate.ContentRating))
            .Select(candidate => (candidate, Score: Score(seed, candidate)))
            .OrderByDescending(pair => pair.Score)
            .ThenByDescending(pair => pair.candidate.Notability)
            .ThenBy(pair => pair.candidate.Title, StringComparer.Ordinal)
            .Take(count)
            .Select(pair => pair.candidate)
            .ToArray();
    }

    public static double Score(TitleEntry left, TitleEntry right)
    {
        var genre = Jaccard(left.Genres, right.Genres);
        var era = 1d - (Math.Min(Math.Abs(left.Year - right.Year), 40) / 40d);
        var people = SharedPeople(left.People, right.People);
        var type = left.Kind == right.Kind ? 0.08d : 0d;
        return (0.55d * genre) + (0.25d * era) + (0.20d * people) + type;
    }

    private static double Jaccard(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        var a = left.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var b = right.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (a.Count == 0 && b.Count == 0)
        {
            return 0;
        }

        var intersection = a.Count(b.Contains);
        var union = a.Union(b, StringComparer.OrdinalIgnoreCase).Count();
        return union == 0 ? 0 : (double)intersection / union;
    }

    private static double SharedPeople(IReadOnlyList<string> left, IReadOnlyList<string> right)
    {
        if (left.Count == 0 || right.Count == 0)
        {
            return 0;
        }

        var names = left.Select(Normalize).ToHashSet(StringComparer.Ordinal);
        var shared = right.Count(person => names.Contains(Normalize(person)));
        return Math.Min(shared, 3) / 3d;
    }

    private static string Normalize(string name) =>
        name.Trim().ToLowerInvariant();
}
