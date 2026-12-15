using System.Text.Json;
using Marquee.Domain.Catalog;

namespace Marquee.CatalogBuilder;

internal static class RecentDiscovery
{
    public const int MovieLimit = 40;

    public const int SeriesLimit = 20;

    public static async Task<IReadOnlyList<SeedTitle>> FindAsync(CachedHttp http, CancellationToken cancellationToken)
    {
        var movies = await QueryAsync(http, FilmQuery, TitleKind.Movie, MovieLimit, cancellationToken);
        var restricted = await QueryAsync(http, Nc17Query, TitleKind.Movie, 8, cancellationToken);
        var series = await QueryAsync(http, SeriesQuery, TitleKind.Series, SeriesLimit, cancellationToken);
        return movies.Concat(restricted).Concat(series).ToArray();
    }

    public static IReadOnlyList<SeedTitle> Novel(IReadOnlyList<SeedTitle> found, IReadOnlyList<SeedTitle> seeds, CatalogDocument? existing)
    {
        var knownTitles = new HashSet<string>(seeds.Select(seed => seed.WikipediaTitle), StringComparer.OrdinalIgnoreCase);
        var knownKeys = new HashSet<string>(StringComparer.Ordinal);
        if (existing is not null)
        {
            foreach (var entry in existing.Entries)
            {
                knownKeys.Add(TitleSearch.Key(entry.Title));
                foreach (var alias in entry.Aliases)
                {
                    knownKeys.Add(TitleSearch.Key(alias));
                }
            }
        }

        var novel = new List<SeedTitle>();
        foreach (var seed in found)
        {
            if (!knownTitles.Add(seed.WikipediaTitle))
            {
                continue;
            }

            var key = TitleSearch.Key(seed.CommonName ?? seed.WikipediaTitle);
            if (knownKeys.Contains(key))
            {
                continue;
            }

            if (seed.WikipediaTitle.Contains("List of", StringComparison.OrdinalIgnoreCase)
                || seed.WikipediaTitle.StartsWith("Category:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            novel.Add(seed);
        }

        return novel;
    }

    private static async Task<List<SeedTitle>> QueryAsync(
        CachedHttp http,
        string sparql,
        TitleKind kind,
        int limit,
        CancellationToken cancellationToken)
    {
        var url = "https://query.wikidata.org/sparql?format=json&query=" + Uri.EscapeDataString(sparql);
        var json = await http.GetAsync(url, delayMs: 0, cancellationToken) ?? throw new InvalidOperationException("Wikidata discovery returned nothing.");
        using var document = JsonDocument.Parse(json);
        var seeds = new List<SeedTitle>();
        if (!document.RootElement.TryGetProperty("results", out var results)
            || !results.TryGetProperty("bindings", out var bindings))
        {
            return seeds;
        }

        foreach (var row in bindings.EnumerateArray())
        {
            if (seeds.Count >= limit)
            {
                break;
            }

            var title = Value(row, "title");
            if (string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            var common = title
                .Replace(" (film)", "", StringComparison.OrdinalIgnoreCase)
                .Replace(" (TV series)", "", StringComparison.OrdinalIgnoreCase)
                .Replace(" (miniseries)", "", StringComparison.OrdinalIgnoreCase)
                .Trim();
            seeds.Add(new SeedTitle(title, kind, string.Equals(common, title, StringComparison.Ordinal) ? null : common));
        }

        return seeds;
    }

    private static string? Value(JsonElement row, string name) =>
        row.TryGetProperty(name, out var cell) && cell.TryGetProperty("value", out var value) ? value.GetString() : null;

    private const string FilmQuery = """
        SELECT ?title ?date WHERE {
          ?item wdt:P31 wd:Q11424 .
          ?item wdt:P577 ?date .
          FILTER(?date >= "2024-01-01T00:00:00Z"^^xsd:dateTime && ?date < "2027-01-01T00:00:00Z"^^xsd:dateTime)
          ?sitelink schema:about ?item ;
                    schema:isPartOf <https://en.wikipedia.org/> ;
                    schema:name ?title .
        }
        ORDER BY DESC(?date)
        LIMIT 40
        """;

    private const string SeriesQuery = """
        SELECT ?title ?date WHERE {
          ?item wdt:P31 wd:Q5398426 .
          ?item wdt:P580 ?date .
          FILTER(?date >= "2024-01-01T00:00:00Z"^^xsd:dateTime && ?date < "2027-01-01T00:00:00Z"^^xsd:dateTime)
          ?sitelink schema:about ?item ;
                    schema:isPartOf <https://en.wikipedia.org/> ;
                    schema:name ?title .
        }
        ORDER BY DESC(?date)
        LIMIT 20
        """;

    private const string Nc17Query = """
        SELECT DISTINCT ?title ?date WHERE {
          ?item wdt:P31 wd:Q11424 .
          ?item wdt:P1657 ?rating .
          ?rating rdfs:label "NC-17"@en .
          ?item wdt:P577 ?date .
          FILTER(?date >= "2018-01-01T00:00:00Z"^^xsd:dateTime && ?date < "2027-01-01T00:00:00Z"^^xsd:dateTime)
          ?sitelink schema:about ?item ;
                    schema:isPartOf <https://en.wikipedia.org/> ;
                    schema:name ?title .
        }
        ORDER BY DESC(?date)
        LIMIT 8
        """;
}
