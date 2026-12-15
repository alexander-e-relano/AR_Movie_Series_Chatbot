namespace Marquee.Domain.Catalog;

public static class Watchlist
{
    public static bool Contains(IReadOnlyList<string> ids, string? id) =>
        !string.IsNullOrWhiteSpace(id) && ids.Any(existing => existing.Equals(id, StringComparison.OrdinalIgnoreCase));

    public static IReadOnlyList<string> Add(IReadOnlyList<string> ids, string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return ids;
        }

        var next = ids.Where(existing => !existing.Equals(id, StringComparison.OrdinalIgnoreCase)).ToList();
        next.Insert(0, id.Trim());
        return next;
    }

    public static IReadOnlyList<string> Remove(IReadOnlyList<string> ids, string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return ids;
        }

        return ids.Where(existing => !existing.Equals(id, StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    public static IReadOnlyList<string> Toggle(IReadOnlyList<string> ids, string? id) =>
        Contains(ids, id) ? Remove(ids, id) : Add(ids, id);
}
