using System.Text.Json;
using Marquee.CatalogBuilder;
using Marquee.Domain.Catalog;

var output = args.FirstOrDefault(argument => !argument.StartsWith('-'))
    ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Marquee.App", "wwwroot", "data", "catalog.json"));
var cache = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".cache"));
Directory.CreateDirectory(Path.GetDirectoryName(output)!);

var seeds = SeedLoader.Load();
Console.WriteLine($"Seeds: {seeds.Count}");
using var http = new CachedHttp(cache);
var wikipedia = new WikipediaClient(http);
var wikidata = new WikidataClient(http);
var tvmaze = new TvmazeClient(http);
using var cancellation = new CancellationTokenSource();

var pages = await wikipedia.FetchAsync(seeds.Select(seed => seed.WikipediaTitle).ToArray(), cancellation.Token);
var alternates = new List<(SeedTitle Seed, string Title)>();
foreach (var seed in seeds)
{
    if (pages.TryGetValue(seed.WikipediaTitle, out var page) && !page.Missing)
    {
        continue;
    }

    foreach (var alternate in AlternateTitles(seed))
    {
        alternates.Add((seed, alternate));
    }
}

if (alternates.Count > 0)
{
    var alternatePages = await wikipedia.FetchAsync(alternates.Select(item => item.Title).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), cancellation.Token);
    foreach (var (seed, title) in alternates)
    {
        if (alternatePages.TryGetValue(title, out var page) && !page.Missing && (!pages.TryGetValue(seed.WikipediaTitle, out var existing) || existing.Missing))
        {
            pages[seed.WikipediaTitle] = page with { RequestedTitle = seed.WikipediaTitle };
        }
    }
}

var qids = pages.Values.Select(page => page.Qid).Where(id => !string.IsNullOrWhiteSpace(id)).Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
var entities = await wikidata.FetchAsync(qids, cancellation.Token);
var labelIds = entities.Values.SelectMany(entity => entity.ReferencedIds()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
var labels = await wikidata.FetchLabelsAsync(labelIds, cancellation.Token);

var mismatched = new List<(SeedTitle Seed, string Title)>();
foreach (var seed in seeds)
{
    if (!pages.TryGetValue(seed.WikipediaTitle, out var page) || page.Missing)
    {
        continue;
    }

    entities.TryGetValue(page.Qid ?? "", out var entity);
    if (!CatalogAssembler.TypeMatches(seed, entity, labels))
    {
        foreach (var alternate in AlternateTitles(seed))
        {
            mismatched.Add((seed, alternate));
        }
    }
}

if (mismatched.Count > 0)
{
    var alternatePages = await wikipedia.FetchAsync(mismatched.Select(item => item.Title).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), cancellation.Token);
    var extraIds = alternatePages.Values.Select(page => page.Qid).Where(id => !string.IsNullOrWhiteSpace(id) && !entities.ContainsKey(id!)).Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    if (extraIds.Length > 0)
    {
        foreach (var pair in await wikidata.FetchAsync(extraIds, cancellation.Token))
        {
            entities[pair.Key] = pair.Value;
        }

        var extraLabels = await wikidata.FetchLabelsAsync(entities.Values.SelectMany(entity => entity.ReferencedIds()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(), cancellation.Token);
        foreach (var pair in extraLabels)
        {
            labels[pair.Key] = pair.Value;
        }
    }

    foreach (var (seed, title) in mismatched)
    {
        if (!alternatePages.TryGetValue(title, out var alternate) || alternate.Missing)
        {
            continue;
        }

        entities.TryGetValue(alternate.Qid ?? "", out var entity);
        if (CatalogAssembler.TypeMatches(seed, entity, labels))
        {
            pages[seed.WikipediaTitle] = alternate with { RequestedTitle = seed.WikipediaTitle };
        }
    }
}

var shows = new Dictionary<string, MazeShow?>(StringComparer.OrdinalIgnoreCase);
var seriesSeeds = seeds.Where(seed => seed.Kind == TitleKind.Series).ToArray();
for (var index = 0; index < seriesSeeds.Length; index++)
{
    var seed = seriesSeeds[index];
    if (index % 20 == 0)
    {
        Console.WriteLine($"TVmaze {index + 1}/{seriesSeeds.Length}");
    }

    MazeShow? show;
        try
        {
            show = await tvmaze.FindAsync(seed, cancellation.Token);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"  TVmaze skip {seed.WikipediaTitle}: {ex.Message}");
            show = null;
        }
    if (show is null)
    {
        shows[seed.WikipediaTitle] = null;
        continue;
    }

    entities.TryGetValue(pages.TryGetValue(seed.WikipediaTitle, out var page) ? page.Qid ?? "" : "", out var entity);
    if (entity?.Seasons is null)
    {
        var seasons = await tvmaze.SeasonCountAsync(show.Id, cancellation.Token);
        show = show with { SeasonCount = seasons };
    }

    shows[seed.WikipediaTitle] = show;
}

var skipped = new List<string>();
var entries = new CatalogAssembler().Build(seeds, pages, entities, labels, shows, skipped);
entries.Sort((left, right) => string.Compare(left.Title, right.Title, StringComparison.OrdinalIgnoreCase));
var document = new CatalogDocument
{
    GeneratedAt = DateTimeOffset.UtcNow,
    Entries = entries.ToArray()
};
var errors = CatalogValidator.Validate(document);
await File.WriteAllTextAsync(output, JsonSerializer.Serialize(document, CatalogJsonContext.Default.CatalogDocument), cancellation.Token);
var skipPath = Path.Combine(cache, "skipped.txt");
await File.WriteAllLinesAsync(skipPath, skipped, cancellation.Token);
Console.WriteLine($"Wrote {entries.Count} entries to {output}");
Console.WriteLine($"Skipped {skipped.Count}. Details: {skipPath}");
if (errors.Count > 0)
{
    Console.WriteLine("Validation:");
    foreach (var error in errors.Take(40))
    {
        Console.WriteLine("  " + error);
    }

    return 2;
}

return 0;

static IEnumerable<string> AlternateTitles(SeedTitle seed)
{
    if (seed.Kind == TitleKind.Movie && !seed.WikipediaTitle.Contains("(film)", StringComparison.OrdinalIgnoreCase))
    {
        yield return seed.WikipediaTitle + " (film)";
    }

    if (seed.Kind == TitleKind.Series
        && !seed.WikipediaTitle.Contains("TV series", StringComparison.OrdinalIgnoreCase)
        && !seed.WikipediaTitle.Contains("miniseries", StringComparison.OrdinalIgnoreCase))
    {
        yield return seed.WikipediaTitle + " (TV series)";
    }
}
