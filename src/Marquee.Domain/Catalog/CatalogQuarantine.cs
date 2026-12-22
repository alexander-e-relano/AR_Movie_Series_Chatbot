namespace Marquee.Domain.Catalog;

public sealed record QuarantineResult(
    TitleEntry[] Kept,
    string[] Skipped,
    bool Catastrophic,
    string? Failure);

public static class CatalogQuarantine
{
    public const double MinimumKeptRatio = 0.9;

    public static QuarantineResult Apply(
        IReadOnlyList<TitleEntry> entries,
        int? previousCount = null,
        int minimumEntries = CatalogValidator.MinimumEntries)
    {
        var kept = new List<TitleEntry>();
        var skipped = new List<string>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in entries)
        {
            var errors = CatalogValidator.ValidateEntry(entry, ids);
            if (errors.Count == 0)
            {
                kept.Add(entry);
                continue;
            }

            var id = string.IsNullOrWhiteSpace(entry.Id) ? "(no id)" : entry.Id;
            var title = string.IsNullOrWhiteSpace(entry.Title) ? "(untitled)" : entry.Title;
            skipped.Add($"{id} | {title} | {errors[0]}");
        }

        if (kept.Count == 0)
        {
            return new QuarantineResult(kept.ToArray(), skipped.ToArray(), true, "The shelf is empty after quarantine.");
        }

        if (kept.Count < minimumEntries)
        {
            return new QuarantineResult(
                kept.ToArray(),
                skipped.ToArray(),
                true,
                $"The shelf fell to {kept.Count} entries; {minimumEntries} are required.");
        }

        if (previousCount is int previous && previous > 0 && kept.Count < previous * MinimumKeptRatio)
        {
            return new QuarantineResult(
                kept.ToArray(),
                skipped.ToArray(),
                true,
                $"The shelf dropped from {previous} to {kept.Count} entries.");
        }

        return new QuarantineResult(kept.ToArray(), skipped.ToArray(), false, null);
    }
}
