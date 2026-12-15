using System.Text.Json;

namespace Marquee.CatalogBuilder;

internal sealed class WikipediaClient(CachedHttp http)
{
    public async Task<Dictionary<string, WikiPage>> FetchAsync(IReadOnlyList<string> titles, CancellationToken cancellationToken)
    {
        var pages = new Dictionary<string, WikiPage>(StringComparer.OrdinalIgnoreCase);
        var pending = titles.Where(title => !string.IsNullOrWhiteSpace(title)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        for (var index = 0; index < pending.Length; index += 12)
        {
            var batch = pending.Skip(index).Take(12).ToArray();
            Console.WriteLine($"Wikipedia {Math.Min(index + batch.Length, pending.Length)}/{pending.Length}");
            var json = await http.PostAsync(
                "https://en.wikipedia.org/w/api.php",
                new Dictionary<string, string>
                {
                    ["action"] = "query",
                    ["format"] = "json",
                    ["redirects"] = "1",
                    ["prop"] = "extracts|pageprops|info",
                    ["inprop"] = "url",
                    ["exintro"] = "1",
                    ["explaintext"] = "1",
                    ["exlimit"] = "20",
                    ["ppprop"] = "wikibase_item",
                    ["titles"] = string.Join('|', batch)
                },
                delayMs: 350,
                cancellationToken);
            if (json is null)
            {
                continue;
            }

            foreach (var (requested, page) in Parse(batch, json))
            {
                pages[requested] = page;
            }
        }

        return pages;
    }

    private static IEnumerable<(string Requested, WikiPage Page)> Parse(IReadOnlyList<string> requested, string json)
    {
        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("query", out var query))
        {
            yield break;
        }

        var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (query.TryGetProperty("normalized", out var normalized))
        {
            foreach (var item in normalized.EnumerateArray())
            {
                aliases[item.GetProperty("from").GetString() ?? ""] = item.GetProperty("to").GetString() ?? "";
            }
        }

        if (query.TryGetProperty("redirects", out var redirects))
        {
            foreach (var item in redirects.EnumerateArray())
            {
                aliases[item.GetProperty("from").GetString() ?? ""] = item.GetProperty("to").GetString() ?? "";
            }
        }

        var byTitle = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        if (query.TryGetProperty("pages", out var pages))
        {
            foreach (var page in pages.EnumerateObject())
            {
                var title = page.Value.TryGetProperty("title", out var titleElement) ? titleElement.GetString() : null;
                if (!string.IsNullOrWhiteSpace(title))
                {
                    byTitle[title] = page.Value;
                }
            }
        }

        foreach (var title in requested)
        {
            var cursor = title;
            var guard = 0;
            while (aliases.TryGetValue(cursor, out var next) && guard++ < 6)
            {
                cursor = next;
            }

            if (!byTitle.TryGetValue(cursor, out var page) && !byTitle.TryGetValue(title, out page))
            {
                yield return (title, new WikiPage(title, title, "", "", null, 0, true));
                continue;
            }

            var missing = page.TryGetProperty("missing", out _) || page.TryGetProperty("invalid", out _);
            var extract = page.TryGetProperty("extract", out var extractElement) ? extractElement.GetString() ?? "" : "";
            var resolved = page.TryGetProperty("title", out var resolvedTitle) ? resolvedTitle.GetString() ?? title : title;
            var url = page.TryGetProperty("fullurl", out var urlElement) ? urlElement.GetString() ?? "" : "";
            var length = page.TryGetProperty("length", out var lengthElement) ? lengthElement.GetInt32() : extract.Length;
            string? qid = null;
            if (page.TryGetProperty("pageprops", out var props) && props.TryGetProperty("wikibase_item", out var qidElement))
            {
                qid = qidElement.GetString();
            }

            var disambiguation = extract.Contains("may refer to", StringComparison.OrdinalIgnoreCase);
            yield return (title, new WikiPage(title, resolved, disambiguation ? "" : extract, url, qid, length, missing || disambiguation));
        }
    }
}
