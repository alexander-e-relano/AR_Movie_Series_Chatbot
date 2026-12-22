using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class EnhancementTests
{
    [Fact]
    public void OneInvalidEntryIsQuarantinedAndValidEntriesRemain()
    {
        var kept = Fixture.Title("Kept Classic", rating: "PG", id: "kept-classic");
        var bad = Fixture.Title("Fargo", kind: TitleKind.Series, year: 2014, rating: "R", seasons: 5, id: "fargo");
        var result = CatalogQuarantine.Apply([kept, bad], previousCount: 1, minimumEntries: 1);

        Assert.False(result.Catastrophic);
        Assert.Equal(["kept-classic"], result.Kept.Select(entry => entry.Id).ToArray());
        Assert.Contains(result.Skipped, line => line.Contains("fargo", StringComparison.Ordinal) && line.Contains("series do not carry a content rating", StringComparison.Ordinal));
    }

    [Fact]
    public void AnEmptyOrCollapsedShelfStillFails()
    {
        var bad = Fixture.Title("Fargo", kind: TitleKind.Series, year: 2014, rating: "R", seasons: 5, id: "fargo");
        var empty = CatalogQuarantine.Apply([bad], previousCount: 1, minimumEntries: 1);
        Assert.True(empty.Catastrophic);
        Assert.Empty(empty.Kept);

        var kept = Enumerable.Range(0, 8).Select(index => Fixture.Title("Title " + index, rating: "PG", id: "title-" + index)).ToArray();
        var dropped = CatalogQuarantine.Apply(kept, previousCount: 10, minimumEntries: 1);
        Assert.True(dropped.Catastrophic);
        Assert.Contains("dropped", dropped.Failure, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void DiscoverQueryRoundTripsAndIgnoresUnknownValues()
    {
        var parsed = DiscoverQuery.Parse("?type=Movie&genre=Thriller&lang=Korean&decade=2010&mood=scary&runtime=short&rating=PG-13&sort=title&q=hero&adult=1&nope=1", ["Thriller", "Comedy"], ["Korean", "Chinese"]);
        Assert.Equal("movie", parsed.Type);
        Assert.Equal("Thriller", parsed.Genre);
        Assert.Equal("Korean", parsed.Language);
        Assert.Equal("2010", parsed.Decade);
        Assert.Equal("scary", parsed.Mood);
        Assert.Equal("short", parsed.Runtime);
        Assert.Equal("PG-13", parsed.Rating);
        Assert.Equal("title", parsed.Sort);
        Assert.Equal("hero", parsed.Query);
        Assert.True(parsed.Adult);

        var formatted = DiscoverQuery.Format(parsed);
        Assert.Contains("type=Movie", formatted);
        Assert.Contains("lang=Korean", formatted);
        Assert.Contains("adult=1", formatted);

        var ignored = DiscoverQuery.Parse("?type=spaceship&genre=Nope&lang=Klingon&decade=2011&rating=TV-Z&sort=sideways&adult=maybe", ["Thriller"], ["Korean"]);
        Assert.Equal("", ignored.Type);
        Assert.Equal("", ignored.Genre);
        Assert.Equal("", ignored.Language);
        Assert.Equal("", ignored.Decade);
        Assert.Equal("", ignored.Rating);
        Assert.Equal("", ignored.Sort);
        Assert.Null(ignored.Adult);
    }

    [Fact]
    public void WatchlistJsonRejectsJunkAndMergesShelfIds()
    {
        var shelf = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "dexter", "inception", "parasite-2019-film" };
        var bad = WatchlistJson.Parse("{nope", shelf);
        Assert.False(bad.Ok);
        Assert.Contains("JSON", bad.Error);

        var parsed = WatchlistJson.Parse("""{"ids":["dexter","missing","inception","dexter"]}""", shelf);
        Assert.True(parsed.Ok);
        Assert.Equal(["dexter", "inception"], parsed.Ids);

        var merged = WatchlistJson.Merge(["dexter"], parsed.Ids);
        Assert.Equal(1, merged.Added);
        Assert.Equal(1, merged.Already);
        Assert.Contains("inception", merged.Ids);
        Assert.Contains("\"ids\"", WatchlistJson.Export(merged.Ids));
    }

    [Fact]
    public void PickFromWatchlistUsesASavedTitleOrSaysTheListIsEmpty()
    {
        var dexter = Fixture.Title("Dexter", kind: TitleKind.Series, year: 2006, seasons: 8, id: "dexter");
        var inception = Fixture.Title("Inception", rating: "PG-13", id: "inception");
        var catalog = new InMemoryTitleCatalog([dexter, inception]);
        var brain = new RulesChatBrain(catalog, new RecommendationEngine(catalog, new SimilarityRanker()), new IntentParser());

        var empty = brain.Reply(new ChatRequest { Message = "pick from my watchlist", Random = new Random(1) });
        Assert.Equal(IntentKind.WatchlistPick, empty.Intent);
        Assert.Empty(empty.Titles);
        Assert.Contains("Discover", empty.Text);

        var picked = brain.Reply(new ChatRequest
        {
            Message = "Pick from my watchlist",
            WatchlistIds = ["dexter"],
            Random = new Random(1)
        });
        Assert.True(picked.KnowsAnswer);
        Assert.Equal("dexter", Assert.Single(picked.Titles).Id);
        Assert.All(picked.Facts, fact => Assert.StartsWith("http", fact.SourceUrl, StringComparison.OrdinalIgnoreCase));
    }
}
