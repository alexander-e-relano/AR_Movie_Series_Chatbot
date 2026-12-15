using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class RatingAndMemeTests
{
    private readonly IntentParser _parser = new();

    [Theory]
    [InlineData("rated R horror", "R", "Horror", true)]
    [InlineData("PG-13 action", "PG-13", "Action", false)]
    [InlineData("unrated films", "NR", null, false)]
    public void ParsesRatingRequests(string message, string rating, string? genre, bool adult)
    {
        var intent = _parser.Parse(message);

        Assert.Equal(IntentKind.Recommend, intent.Kind);
        Assert.Equal(rating, intent.Rating);
        Assert.Equal(adult, intent.IncludeAdult);
        if (genre is null)
        {
            Assert.Empty(intent.Genres);
            Assert.Equal(TitleKind.Movie, intent.Type);
        }
        else
        {
            Assert.Contains(genre, intent.Genres);
        }
    }

    [Fact]
    public void NrIsNotAnAdultRating()
    {
        Assert.False(ContentRatings.IsAdult("NR"));
        Assert.False(ContentRatings.IsAdult("Not Rated (NR)"));
        Assert.Equal("Not Rated (NR)", ContentRatings.Label("NR"));
        Assert.True(ContentRatings.IsMpaOrNr("NR"));
        Assert.True(ContentRatings.IsMpaOrNr("PG-13"));
        Assert.False(ContentRatings.IsMpaOrNr("TV-MA"));
    }

    [Fact]
    public void BrowseSortsByRatingAndYear()
    {
        var catalog = new InMemoryTitleCatalog(
        [
            Fixture.Title("Old Gentle", year: 1990, rating: "PG", runtime: 90),
            Fixture.Title("New Harsh", year: 2010, rating: "R", runtime: 140),
            Fixture.Title("Middle", year: 2000, rating: "PG-13", runtime: 110)
        ]);
        var engine = new RecommendationEngine(catalog, new SimilarityRanker());

        var byRating = engine.Browse(new RecommendationQuery { IncludeAdult = true, Sort = "rating" });
        Assert.Equal(["New Harsh", "Middle", "Old Gentle"], byRating.Select(entry => entry.Title).ToArray());

        var byYear = engine.Browse(new RecommendationQuery { IncludeAdult = true, Sort = "year-desc" });
        Assert.Equal("New Harsh", byYear[0].Title);

        var onlyR = engine.Browse(new RecommendationQuery { Rating = "R" });
        Assert.Equal(["New Harsh"], onlyR.Select(entry => entry.Title).ToArray());
    }

    [Theory]
    [InlineData("Drop a meme from the Dexter series")]
    [InlineData("meme from Dexter")]
    [InlineData("drop a meme from the dexter series")]
    public void DexterPhrasingFindsDoakes(string message)
    {
        var intent = _parser.Parse(message);
        Assert.Equal(IntentKind.Meme, intent.Kind);
        Assert.Contains("dexter", intent.TitleQuery, StringComparison.OrdinalIgnoreCase);

        var brain = new RulesChatBrain(new InMemoryTitleCatalog([]), new RecommendationEngine(new InMemoryTitleCatalog([]), new SimilarityRanker()), _parser);
        var reply = brain.Reply(new ChatRequest { Message = message });

        Assert.Contains("Surprise, motherf***er.", reply.Text);
        Assert.Contains("Sgt. James Doakes", reply.Text);
        Assert.Contains("Dexter", reply.Text);
        Assert.Equal("VLljKzBZ2uPfYDpsNV", reply.MemeMediaId);
        Assert.DoesNotContain("motherfucker", reply.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void RandomMemeHidesAdultLinesUntilAsked()
    {
        var safe = Enumerable.Range(0, 40).Select(seed => MemeBank.Pick(new Random(seed), includeAdult: false)).ToArray();
        Assert.DoesNotContain(safe, line => line.Adult);
        Assert.Contains(Enumerable.Range(0, 80), seed => MemeBank.Pick(new Random(seed), includeAdult: true).Adult);
        Assert.Contains(MemeBank.All, line => line.Adult && line.Work == "Dexter");
    }

    [Fact]
    public void MissingMemeOffersTriviaAndANeighborLine()
    {
        var quiet = Fixture.Title("Quiet Harbor", year: 1995, genres: ["Family", "Comedy"], id: "quiet-harbor");
        var toy = Fixture.Title("Toy Story", year: 1995, genres: ["Family", "Comedy"], id: "toy-story");
        var catalog = new InMemoryTitleCatalog([quiet, toy]);
        var brain = new RulesChatBrain(catalog, new RecommendationEngine(catalog, new SimilarityRanker()), _parser);

        var reply = brain.Reply(new ChatRequest { Message = "meme from Quiet Harbor" });

        Assert.Contains("Quiet Harbor", reply.Text);
        Assert.Contains("won't invent", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("To infinity and beyond!", reply.Text);
        Assert.NotEmpty(reply.Facts);
        Assert.Equal("12R2bKfxceemNq", reply.MemeMediaId);
    }
}
