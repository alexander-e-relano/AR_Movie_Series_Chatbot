using System.Reflection;
using Marquee.Domain.Catalog;

namespace Marquee.CatalogBuilder;

internal static class SeedLoader
{
    public static IReadOnlyList<SeedTitle> Load()
    {
        var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("Marquee.CatalogBuilder.seeds.txt")
            ?? throw new InvalidOperationException("seeds.txt is not embedded.");
        using var reader = new StreamReader(resource);
        var seeds = new List<SeedTitle>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0 || trimmed.StartsWith('#'))
            {
                continue;
            }

            var parts = trimmed.Split('|');
            if (parts.Length < 2)
            {
                continue;
            }

            var kind = parts[0].Trim() switch
            {
                "M" => TitleKind.Movie,
                "S" => TitleKind.Series,
                _ => throw new InvalidOperationException($"Unknown seed kind in '{trimmed}'.")
            };
            var title = parts[1].Trim();
            if (!seen.Add(title))
            {
                continue;
            }

            var common = parts.Length > 2 && !string.IsNullOrWhiteSpace(parts[2]) ? parts[2].Trim() : null;
            seeds.Add(new SeedTitle(title, kind, common));
        }

        return seeds;
    }
}
