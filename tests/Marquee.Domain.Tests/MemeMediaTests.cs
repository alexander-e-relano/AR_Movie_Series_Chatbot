using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class MemeMediaTests
{
    [Fact]
    public void EveryLineHasAMediaIdOrAnExplicitNone()
    {
        Assert.NotEmpty(MemeBank.All);
        Assert.Contains(MemeBank.All, line => line.MediaId is not null);
        Assert.Contains(MemeBank.All, line => line.MediaId is null);

        foreach (var line in MemeBank.All)
        {
            if (line.MediaId is null)
            {
                Assert.Equal(GiphyMedia.None, line.Provider);
                Assert.Equal(GiphyMedia.NoClipNote, line.Attribution);
            }
            else
            {
                Assert.False(string.IsNullOrWhiteSpace(line.MediaId));
                Assert.Equal(GiphyMedia.Provider, line.Provider);
                Assert.Equal(GiphyMedia.Attribution, line.Attribution);
                Assert.DoesNotContain(' ', line.MediaId);
            }
        }
    }

    [Fact]
    public void MemeReplyCarriesTheCuratedClip()
    {
        var catalog = new InMemoryTitleCatalog(
        [
            Fixture.Title("Toy Story", year: 1995, genres: ["Family"], id: "toy-story")
        ]);
        var brain = new RulesChatBrain(catalog, new RecommendationEngine(catalog, new SimilarityRanker()), new IntentParser());

        var reply = brain.Reply(new ChatRequest { Message = "meme from Toy Story" });

        Assert.Equal("12R2bKfxceemNq", reply.MemeMediaId);
        Assert.Equal(GiphyMedia.Provider, reply.MemeProvider);
        Assert.Equal(GiphyMedia.Attribution, reply.MemeAttribution);
        Assert.Contains("To infinity and beyond!", reply.Text);
    }

    [Fact]
    public void LineWithoutASafeClipStaysTextOnly()
    {
        var catalog = new InMemoryTitleCatalog(
        [
            Fixture.Title("The Godfather", year: 1972, genres: ["Crime"], id: "the-godfather")
        ]);
        var brain = new RulesChatBrain(catalog, new RecommendationEngine(catalog, new SimilarityRanker()), new IntentParser());

        var reply = brain.Reply(new ChatRequest { Message = "meme from The Godfather" });

        Assert.Null(reply.MemeMediaId);
        Assert.Equal(GiphyMedia.None, reply.MemeProvider);
        Assert.Equal(GiphyMedia.NoClipNote, reply.MemeAttribution);
        Assert.Contains("offer he can't refuse", reply.Text);
    }
}
