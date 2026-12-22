using System.Text.Json;
using Marquee.CatalogBuilder;
using Marquee.Domain.Catalog;

var output = args.FirstOrDefault(argument => !argument.StartsWith('-'))
    ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Marquee.App", "wwwroot", "data", "catalog.json"));
var cache = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".cache"));
Directory.CreateDirectory(Path.GetDirectoryName(output)!);

if (args.Any(argument => string.Equals(argument, "--clean-titles", StringComparison.OrdinalIgnoreCase)))
{
    return await CleanTitlesAsync(output);
}

if (args.Any(argument => string.Equals(argument, "--languages", StringComparison.OrdinalIgnoreCase)))
{
    return await FillLanguagesAsync(output, cache);
}

var refresh = args.Any(argument => string.Equals(argument, "--refresh", StringComparison.OrdinalIgnoreCase));
var seeds = SeedLoader.Load().ToList();
using var http = new CachedHttp(cache);
using var cancellation = new CancellationTokenSource();
CatalogDocument? existing = null;
if (File.Exists(output))
{
    await using var existingStream = File.OpenRead(output);
    existing = await JsonSerializer.DeserializeAsync(existingStream, CatalogJsonContext.Default.CatalogDocument, cancellation.Token);
}

if (refresh)
{
    Console.WriteLine("Discovering recent films and series from Wikidata.");
    var found = await RecentDiscovery.FindAsync(http, cancellation.Token);
    var novel = RecentDiscovery.Novel(found, seeds, existing);
    Console.WriteLine($"Recent titles not already on the shelf: {novel.Count}");
    if (novel.Count > 0)
    {
        var discoveredPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "discovered-seeds.txt"));
        Directory.CreateDirectory(Path.GetDirectoryName(discoveredPath)!);
        await File.AppendAllLinesAsync(
            discoveredPath,
            novel.Select(seed => seed.Kind == TitleKind.Movie
                ? $"M|{seed.WikipediaTitle}|{seed.CommonName}"
                : $"S|{seed.WikipediaTitle}|{seed.CommonName}"),
            cancellation.Token);
        seeds.AddRange(novel);
    }
}

Console.WriteLine($"Seeds: {seeds.Count}");
var wikipedia = new WikipediaClient(http);
var wikidata = new WikidataClient(http);
var tvmaze = new TvmazeClient(http);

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
        if (alternatePages.TryGetValue(title, out var page) && !page.Missing && (!pages.TryGetValue(seed.WikipediaTitle, out var already) || already.Missing))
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
var document = CatalogHygiene.Apply(DisplayTitles.Apply(existing is null
    ? new CatalogDocument { GeneratedAt = DateTimeOffset.UtcNow, Entries = entries.ToArray() }
    : CatalogMerge.Merge(existing, entries)));
var quarantine = CatalogQuarantine.Apply(document.Entries, existing?.Entries.Length);
foreach (var line in quarantine.Skipped)
{
    skipped.Add(line);
    Console.WriteLine("Quarantined " + line);
}

document = document with { Entries = quarantine.Kept };
var errors = CatalogValidator.Validate(document);
var skipPath = Path.Combine(cache, "skipped.txt");
await File.WriteAllLinesAsync(skipPath, skipped, cancellation.Token);
var quarantinePath = Path.Combine(Path.GetDirectoryName(output)!, "catalog-skipped.txt");
await File.WriteAllLinesAsync(quarantinePath, quarantine.Skipped, cancellation.Token);
Console.WriteLine($"Skipped {skipped.Count}. Details: {skipPath}");
if (quarantine.Skipped.Length > 0)
{
    Console.WriteLine($"Quarantined {quarantine.Skipped.Length} entries. Details: {quarantinePath}");
}

if (quarantine.Catastrophic)
{
    Console.WriteLine("Refused to write the shelf. " + quarantine.Failure);
    return 2;
}

if (existing is not null && CatalogMerge.SameShelf(existing, document))
{
    Console.WriteLine($"Shelf unchanged ({document.Entries.Length} entries).");
}
else if (errors.Count == 0)
{
    await File.WriteAllTextAsync(output, JsonSerializer.Serialize(document, CatalogJsonContext.Default.CatalogDocument), cancellation.Token);
    Console.WriteLine($"Wrote {document.Entries.Length} entries to {output}");
}
else
{
    Console.WriteLine($"Refused to write an invalid shelf ({document.Entries.Length} entries).");
    Console.WriteLine("Validation:");
    foreach (var error in errors.Take(40))
    {
        Console.WriteLine("  " + error);
    }

    return 2;
}

return 0;

static async Task<int> FillLanguagesAsync(string output, string cache)
{
    if (!File.Exists(output))
    {
        Console.WriteLine($"No catalog at {output}");
        return 2;
    }

    await using var stream = File.OpenRead(output);
    var existing = await JsonSerializer.DeserializeAsync(stream, CatalogJsonContext.Default.CatalogDocument)
        ?? throw new InvalidOperationException("Catalog did not parse.");
    using var http = new CachedHttp(cache);
    var filled = CatalogHygiene.Apply(await LanguageBackfill.ApplyAsync(existing, http, CancellationToken.None) with { GeneratedAt = existing.GeneratedAt });
    var errors = CatalogValidator.Validate(filled);
    if (errors.Count > 0)
    {
        foreach (var error in errors.Take(20))
        {
            Console.WriteLine(error);
        }

        return 2;
    }

    if (CatalogMerge.SameShelf(existing, filled))
    {
        Console.WriteLine($"Languages already recorded ({filled.Entries.Length} entries).");
        return 0;
    }

    await File.WriteAllTextAsync(output, JsonSerializer.Serialize(filled, CatalogJsonContext.Default.CatalogDocument));
    Console.WriteLine($"Recorded original languages on {filled.Entries.Length} entries.");
    return 0;
}

static async Task<int> CleanTitlesAsync(string output)
{
    if (!File.Exists(output))
    {
        Console.WriteLine($"No catalog at {output}");
        return 2;
    }

    await using var stream = File.OpenRead(output);
    var existing = await JsonSerializer.DeserializeAsync(stream, CatalogJsonContext.Default.CatalogDocument)
        ?? throw new InvalidOperationException("Catalog did not parse.");
    var cleaned = DisplayTitles.Apply(existing) with { GeneratedAt = existing.GeneratedAt };
    var errors = CatalogValidator.Validate(cleaned);
    if (errors.Count > 0)
    {
        foreach (var error in errors.Take(20))
        {
            Console.WriteLine(error);
        }

        return 2;
    }

    if (CatalogMerge.SameShelf(existing, cleaned))
    {
        Console.WriteLine($"Titles already clean ({cleaned.Entries.Length} entries).");
        return 0;
    }

    await File.WriteAllTextAsync(output, JsonSerializer.Serialize(cleaned, CatalogJsonContext.Default.CatalogDocument));
    Console.WriteLine($"Cleaned display titles in {cleaned.Entries.Length} entries.");
    return 0;
}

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
