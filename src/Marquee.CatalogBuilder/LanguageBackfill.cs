using System.Text.Json;
using System.Text.RegularExpressions;
using Marquee.Domain.Catalog;

namespace Marquee.CatalogBuilder;

internal static partial class LanguageBackfill
{
    public static async Task<CatalogDocument> ApplyAsync(CatalogDocument catalog, CachedHttp http, CancellationToken cancellationToken)
    {
        var films = await FilmLanguagesAsync(catalog.Entries, http, cancellationToken);
        var series = await SeriesLanguagesAsync(catalog.Entries, http, cancellationToken);
        var entries = catalog.Entries.Select(entry =>
        {
            if (entry.Kind == TitleKind.Movie && Qid(entry.WikidataUrl) is string qid && films.TryGetValue(qid, out var filmLanguages))
            {
                return entry with { OriginalLanguages = filmLanguages };
            }

            if (entry.Kind == TitleKind.Series && ShowId(entry.TvmazeUrl) is int showId && series.TryGetValue(showId, out var seriesLanguages))
            {
                return entry with { OriginalLanguages = seriesLanguages };
            }

            return entry with { OriginalLanguages = entry.OriginalLanguages ?? [] };
        }).ToArray();
        var known = entries.Count(entry => entry.OriginalLanguages.Length > 0);
        Console.WriteLine($"Original language known for {known} of {entries.Length} titles.");
        return catalog with { Entries = entries };
    }

    private static async Task<Dictionary<string, string[]>> FilmLanguagesAsync(
        IReadOnlyList<TitleEntry> entries,
        CachedHttp http,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        var qids = entries
            .Where(entry => entry.Kind == TitleKind.Movie)
            .Select(entry => Qid(entry.WikidataUrl))
            .Where(id => id is not null)
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        foreach (var qid in qids)
        {
            result[qid] = [];
        }

        for (var index = 0; index < qids.Length; index += 40)
        {
            var batch = qids.Skip(index).Take(40).ToArray();
            Console.WriteLine($"Wikidata languages {Math.Min(index + batch.Length, qids.Length)}/{qids.Length}");
            var values = string.Join(' ', batch.Select(id => "wd:" + id));
            var sparql = "SELECT ?item ?langLabel WHERE { VALUES ?item { " + values + " } ?item wdt:P364 ?lang . SERVICE wikibase:label { bd:serviceParam wikibase:language \"en\". } }";
            var url = "https://query.wikidata.org/sparql?format=json&query=" + Uri.EscapeDataString(sparql);
            var json = await http.GetAsync(url, delayMs: 350, cancellationToken);
            if (json is null)
            {
                foreach (var id in batch)
                {
                    result.Remove(id);
                }

                continue;
            }

            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("results", out var results)
                || !results.TryGetProperty("bindings", out var bindings))
            {
                continue;
            }

            var grouped = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in bindings.EnumerateArray())
            {
                var item = Value(row, "item");
                var label = Languages.Normalize(Value(row, "langLabel"));
                var id = item is null ? null : Qid(item);
                if (id is null || label is null)
                {
                    continue;
                }

                if (!grouped.TryGetValue(id, out var names))
                {
                    names = [];
                    grouped[id] = names;
                }

                if (!names.Contains(label, StringComparer.OrdinalIgnoreCase))
                {
                    names.Add(label);
                }
            }

            foreach (var pair in grouped)
            {
                result[pair.Key] = pair.Value.ToArray();
            }
        }

        return result;
    }

    private static async Task<Dictionary<int, string[]>> SeriesLanguagesAsync(
        IReadOnlyList<TitleEntry> entries,
        CachedHttp http,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, string[]>();
        var shows = entries
            .Where(entry => entry.Kind == TitleKind.Series)
            .Select(entry => ShowId(entry.TvmazeUrl))
            .Where(id => id is not null)
            .Select(id => id!.Value)
            .Distinct()
            .ToArray();
        for (var index = 0; index < shows.Length; index++)
        {
            if (index % 20 == 0)
            {
                Console.WriteLine($"TVmaze languages {index + 1}/{shows.Length}");
            }

            var id = shows[index];
            var json = await http.GetAsync($"https://api.tvmaze.com/shows/{id}", delayMs: 550, cancellationToken);
            if (json is null)
            {
                continue;
            }

            using var document = JsonDocument.Parse(json);
            var language = document.RootElement.TryGetProperty("language", out var element) && element.ValueKind == JsonValueKind.String
                ? Languages.Normalize(element.GetString())
                : null;
            result[id] = language is null ? [] : [language];
        }

        return result;
    }

    private static string? Qid(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var match = QidPattern().Match(url);
        return match.Success ? match.Value : null;
    }

    private static int? ShowId(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return null;
        }

        var match = ShowPattern().Match(url);
        return match.Success && int.TryParse(match.Groups[1].Value, out var id) ? id : null;
    }

    private static string? Value(JsonElement row, string name) =>
        row.TryGetProperty(name, out var cell) && cell.TryGetProperty("value", out var value) ? value.GetString() : null;

    [GeneratedRegex(@"Q\d+", RegexOptions.IgnoreCase)]
    private static partial Regex QidPattern();

    [GeneratedRegex(@"tvmaze\.com/shows/(\d+)", RegexOptions.IgnoreCase)]
    private static partial Regex ShowPattern();
}
