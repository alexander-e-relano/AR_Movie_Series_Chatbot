using Marquee.Domain.Catalog;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class DiscoverFacetTests
{
    [Fact]
    public void EmptyRatingsStayHiddenAndASelectedEmptyValueRemains()
    {
        var gentle = Fixture.Title("Gentle", rating: "PG", id: "gentle");
        var stricter = Fixture.Title("Stricter", rating: "PG-13", id: "stricter", year: 2010);
        var adult = Fixture.Title("Adult", rating: "R", id: "adult", year: 2011);
        var engine = new RecommendationEngine(new InMemoryTitleCatalog([gentle, stricter, adult]), new SimilarityRanker());
        var basis = new RecommendationQuery();

        var hidden = DiscoverFacets.Ratings(engine, basis, adultToggle: false, selected: null);
        Assert.Contains("PG", hidden);
        Assert.Contains("PG-13", hidden);
        Assert.Contains("R", hidden);
        Assert.DoesNotContain("TV-Y", hidden);
        Assert.DoesNotContain("TV-MA", hidden);
        Assert.DoesNotContain("TV-G", hidden);

        var kept = DiscoverFacets.Ratings(engine, basis, adultToggle: false, selected: "TV-Y");
        Assert.Contains("TV-Y", kept);
        Assert.Empty(engine.Browse(new RecommendationQuery { Rating = "TV-Y" }));
    }

    [Fact]
    public void LanguageOptionsFollowTheOtherFilters()
    {
        var koreanDrama = Fixture.Title("Korean Drama", genres: ["Drama"], id: "korean-drama") with { OriginalLanguages = ["Korean"] };
        var frenchComedy = Fixture.Title("French Comedy", genres: ["Comedy"], id: "french-comedy", year: 2018) with { OriginalLanguages = ["French"] };
        var unknown = Fixture.Title("Quiet", genres: ["Drama"], id: "quiet", year: 2001);
        var engine = new RecommendationEngine(new InMemoryTitleCatalog([koreanDrama, frenchComedy, unknown]), new SimilarityRanker());
        var basis = new RecommendationQuery { Genres = ["Drama"] };

        var choices = DiscoverFacets.LanguageOptions(engine, basis, selected: "French");
        Assert.Contains(Languages.International, choices.Groups);
        Assert.Contains("Korean", choices.Names);
        Assert.DoesNotContain("French", choices.Names.Take(choices.Names.Count - 1));
        Assert.Equal("French", choices.Names[^1]);
    }
}
