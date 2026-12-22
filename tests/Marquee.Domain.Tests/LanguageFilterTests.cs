using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class LanguageFilterTests
{
    [Fact]
    public void EnglishInternationalAndANamedLanguageStaySeparateFromUnknown()
    {
        var english = Fixture.Title("English Story", id: "english-story") with { OriginalLanguages = ["English"] };
        var korean = Fixture.Title("Korean Story", id: "korean-story", year: 2019) with { OriginalLanguages = ["Korean"] };
        var both = Fixture.Title("Both Story", id: "both-story", year: 2016) with { OriginalLanguages = ["English", "French"] };
        var unknown = Fixture.Title("Unknown Story", id: "unknown-story", year: 2011);
        var engine = Engine(english, korean, both, unknown);

        var englishHits = engine.Browse(new RecommendationQuery { Language = Languages.English });
        Assert.Contains(englishHits, entry => entry.Id == "english-story");
        Assert.Contains(englishHits, entry => entry.Id == "both-story");
        Assert.DoesNotContain(englishHits, entry => entry.Id == "korean-story");
        Assert.DoesNotContain(englishHits, entry => entry.Id == "unknown-story");

        var international = engine.Browse(new RecommendationQuery { Language = Languages.International });
        Assert.Equal(["korean-story"], international.Select(entry => entry.Id).ToArray());

        var named = engine.Browse(new RecommendationQuery { Language = "Korean" });
        Assert.Equal(["korean-story"], named.Select(entry => entry.Id).ToArray());

        Assert.Equal(4, engine.Browse(new RecommendationQuery()).Count);
    }

    [Fact]
    public void AmericanEnglishStaysInTheEnglishGroup()
    {
        var entry = Fixture.Title("Dialect") with { OriginalLanguages = ["American English"] };
        Assert.Equal("American English", entry.OriginalLanguages.Single());
        Assert.True(Languages.IsEnglish(entry));
        Assert.False(Languages.IsInternational(entry));
        Assert.Equal(Languages.English, Languages.Canonical("American English"));
        Assert.Equal(Languages.English, Languages.Canonical("British English"));
    }

    [Fact]
    public void RegionalVariantsFoldIntoTheBaseLanguageAndEmptyOptionsStayHidden()
    {
        var american = Fixture.Title("American Story", id: "american-story", genres: ["Comedy"]) with { OriginalLanguages = ["American English"] };
        var brazilian = Fixture.Title("Brazilian Story", id: "brazilian-story", year: 2019, genres: ["Drama"]) with { OriginalLanguages = ["Brazilian Portuguese"] };
        var mandarin = Fixture.Title("Mandarin Story", id: "mandarin-story", year: 2018, genres: ["Action"]) with { OriginalLanguages = ["Singaporean Mandarin"] };
        var signed = Fixture.Title("Signed Story", id: "signed-story", year: 2017, genres: ["Thriller"]) with { OriginalLanguages = ["Japanese Sign Language"] };
        Assert.Equal(["American English"], american.OriginalLanguages);
        Assert.Equal("Portuguese", Languages.Canonical("Brazilian Portuguese"));
        Assert.Equal("Chinese", Languages.Canonical("Standard Taiwanese Mandarin"));
        Assert.Equal("Chinese", Languages.Canonical("Mandarin"));
        Assert.Equal("Chinese", Languages.Canonical("Putonghua"));
        Assert.Null(Languages.Stored("parseltongue"));
        Assert.Equal("Japanese Sign Language", Languages.Canonical("Japanese Sign Language"));
        Assert.Equal("Old English", Languages.Canonical("Old English"));

        var engine = Engine(american, brazilian, mandarin, signed);
        var portuguese = engine.Browse(new RecommendationQuery { Language = "Portuguese" });
        Assert.Equal(["brazilian-story"], portuguese.Select(entry => entry.Id).ToArray());
        var japanese = engine.Browse(new RecommendationQuery { Language = "Japanese" });
        Assert.Empty(japanese);

        var choices = DiscoverFacets.LanguageOptions(engine, new RecommendationQuery(), selected: null);
        Assert.Contains(Languages.English, choices.Groups);
        Assert.DoesNotContain("American English", choices.Names);
        Assert.DoesNotContain(Languages.English, choices.Names);
        Assert.Contains("Portuguese", choices.Names);
        Assert.Contains("Chinese", choices.Names);
        Assert.DoesNotContain("Mandarin", choices.Names);
        Assert.Contains("Japanese Sign Language", choices.Names);
        Assert.DoesNotContain("Singaporean Mandarin", choices.Names);

        var dramaOnly = DiscoverFacets.LanguageOptions(engine, new RecommendationQuery { Genres = ["Drama"] }, selected: null);
        Assert.Equal(["Portuguese"], dramaOnly.Names);
        Assert.DoesNotContain("Chinese", dramaOnly.Names);
    }

    [Fact]
    public void NormalizeKeepsARealNameAndDropsUnknownMarkers()
    {
        Assert.Equal("Korean", Languages.Normalize(" Korean "));
        Assert.Null(Languages.Normalize("no linguistic content"));
        Assert.Null(Languages.Normalize("Q1860"));
        Assert.Null(Languages.Normalize("en"));
    }

    [Fact]
    public void KoreanMoviesParsesAsALanguageRecommendation()
    {
        var intent = new IntentParser().Parse("korean movies");
        Assert.Equal(IntentKind.Recommend, intent.Kind);
        Assert.Equal("Korean", intent.Language);
        Assert.Equal(TitleKind.Movie, intent.Type);
    }

    [Fact]
    public void ATitleThatMerelyContainsEnglishStaysATitleLookup()
    {
        var intent = new IntentParser().Parse("the english patient");
        Assert.Equal(IntentKind.AboutTitle, intent.Kind);
        Assert.Null(intent.Language);
    }

    [Fact]
    public void MergeFillsLanguageWithoutWipingAKnownOne()
    {
        var existing = new CatalogDocument
        {
            GeneratedAt = DateTimeOffset.Parse("2026-12-01T00:00:00Z"),
            Entries = [Fixture.Title("Kept", id: "kept") with { OriginalLanguages = ["Korean"] }]
        };
        var blank = Fixture.Title("Kept", id: "kept") with { OriginalLanguages = [] };
        var merged = CatalogMerge.Merge(existing, [blank]);
        Assert.Equal(["Korean"], merged.Entries.Single().OriginalLanguages);

        var learned = Fixture.Title("Kept", id: "kept") with { OriginalLanguages = ["Japanese"] };
        var updated = CatalogMerge.Merge(existing, [learned]);
        Assert.Equal(["Japanese"], updated.Entries.Single().OriginalLanguages);
    }

    private static RecommendationEngine Engine(params TitleEntry[] entries) =>
        new(new InMemoryTitleCatalog(entries), new SimilarityRanker());
}
