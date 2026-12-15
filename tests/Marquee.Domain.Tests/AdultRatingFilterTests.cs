using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class AdultRatingFilterTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("G", false)]
    [InlineData("PG", false)]
    [InlineData("PG-13", false)]
    [InlineData("TV-14", false)]
    [InlineData("TV-PG", false)]
    [InlineData("FSK 12", false)]
    [InlineData("R", true)]
    [InlineData("Rated R", true)]
    [InlineData("NC-17", true)]
    [InlineData("TV-MA", true)]
    [InlineData("X", true)]
    [InlineData("18", true)]
    [InlineData("FSK 18", true)]
    public void ClassifiesAdultRatings(string? rating, bool adult)
    {
        Assert.Equal(adult, ContentRatings.IsAdult(rating));
    }

    [Fact]
    public void RecommendationsSkipAdultTitlesUnlessAsked()
    {
        var gentle = Fixture.Title("Gentle Horror", genres: ["Horror"], rating: "PG-13", notability: 50);
        var harsh = Fixture.Title("Harsh Horror", genres: ["Horror"], rating: "R", notability: 5000);
        var show = Fixture.Title("Late Show", kind: TitleKind.Series, genres: ["Horror"], rating: "TV-MA", runtime: 50, seasons: 3, notability: 4000);
        var catalog = new InMemoryTitleCatalog([gentle, harsh, show]);
        var engine = new RecommendationEngine(catalog, new SimilarityRanker());

        var safe = engine.Recommend(new RecommendationQuery { Mood = "scary" }, 5);
        Assert.DoesNotContain(safe.Titles, title => ContentRatings.IsAdult(title.ContentRating));
        Assert.Contains(safe.Titles, title => title.Title == "Gentle Horror");
        Assert.True(safe.AdultTitlesHidden);

        var asked = engine.Recommend(new RecommendationQuery { Mood = "scary", IncludeAdult = true }, 5);
        Assert.Contains(asked.Titles, title => title.ContentRating == "R");
        Assert.Contains(asked.Titles, title => title.ContentRating == "TV-MA");
    }

    [Fact]
    public void AskingForRatedRIncludesAdultTitles()
    {
        var catalog = new InMemoryTitleCatalog(
        [
            Fixture.Title("Gentle Horror", genres: ["Horror"], rating: "PG-13"),
            Fixture.Title("Harsh Horror", genres: ["Horror"], rating: "R", notability: 20)
        ]);
        var brain = new RulesChatBrain(catalog, new RecommendationEngine(catalog, new SimilarityRanker()), new IntentParser());

        var reply = brain.Reply(new ChatRequest { Message = "something scary and R-rated" });

        Assert.Contains(reply.Titles, title => title.ContentRating == "R");
    }

    [Fact]
    public void MoreLikeAnAdultTitleMayStayInThatAisle()
    {
        var seed = Fixture.Title("Saw", genres: ["Horror"], rating: "R");
        var neighbor = Fixture.Title("Neighbor", genres: ["Horror", "Thriller"], rating: "R", year: 2005);
        var catalog = new InMemoryTitleCatalog([seed, neighbor, Fixture.Title("Cartoon", genres: ["Animation"], rating: "G")]);
        var engine = new RecommendationEngine(catalog, new SimilarityRanker());

        var matches = engine.MoreLike(seed, new RecommendationQuery(), 4);

        Assert.Contains(matches, title => title.Title == "Neighbor");
    }
}
