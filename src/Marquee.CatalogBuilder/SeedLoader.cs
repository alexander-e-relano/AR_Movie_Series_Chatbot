using System.Reflection;
using Marquee.Domain.Catalog;

namespace Marquee.CatalogBuilder;

internal static class SeedLoader
{
    public static IReadOnlyList<SeedTitle> Load()
    {
        var seeds = new List<SeedTitle>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Read("Marquee.CatalogBuilder.seeds.txt", required: true);
        Read("Marquee.CatalogBuilder.discovered-seeds.txt", required: false);
        return seeds;

        void Read(string name, bool required)
        {
            var resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (resource is null)
            {
                if (required)
                {
                    throw new InvalidOperationException($"{name} is not embedded.");
                }

                return;
            }

            using var reader = new StreamReader(resource);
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
        }
    }
}
