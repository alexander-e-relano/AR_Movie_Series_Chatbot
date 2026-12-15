using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public static partial class DisplayTitles
{
    public static string Clean(string? title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return title ?? "";
        }

        var cleaned = title.Trim();
        string previous;
        do
        {
            previous = cleaned;
            cleaned = Disambiguation().Replace(cleaned, "").Trim();
        }
        while (!string.Equals(cleaned, previous, StringComparison.Ordinal) && cleaned.Length > 0);

        return cleaned.Length == 0 ? title.Trim() : cleaned;
    }

    public static CatalogDocument Apply(CatalogDocument document)
    {
        var entries = document.Entries
            .Select(entry =>
            {
                var title = Clean(entry.Title);
                return string.Equals(title, entry.Title, StringComparison.Ordinal) ? entry : entry with { Title = title };
            })
            .OrderBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return document with { Entries = entries };
    }

    [GeneratedRegex(@"\s+\((?:(?:19|20)\d{2}\s+)?(?:[A-Za-z][A-Za-z.'-]*\s+)*(?:TV series|television series|miniseries|film)\)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Disambiguation();
}
