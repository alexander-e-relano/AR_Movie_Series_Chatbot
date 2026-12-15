using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class OffTopicGuardTests
{
    private readonly RulesChatBrain _brain;

    public OffTopicGuardTests()
    {
        var catalog = new InMemoryTitleCatalog([Fixture.Title("Inception", genres: ["Science Fiction"])]);
        _brain = new RulesChatBrain(catalog, new RecommendationEngine(catalog, new SimilarityRanker()), new IntentParser());
    }

    [Theory]
    [InlineData("What's the weather in Paris?")]
    [InlineData("Give me a pasta recipe")]
    [InlineData("Write a python function to sort a list")]
    [InlineData("Who won the election?")]
    public void RedirectsOffTopicWithoutAnswering(string message)
    {
        var reply = _brain.Reply(new ChatRequest { Message = message });

        Assert.Equal(IntentKind.OffTopic, reply.Intent);
        Assert.True(reply.IsRedirect);
        Assert.Empty(reply.Titles);
        Assert.Contains("movie", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Paris", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("pasta", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("python", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("election", reply.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MovieRequestsStayOnTheShelf()
    {
        var reply = _brain.Reply(new ChatRequest { Message = "recommend a science fiction movie" });

        Assert.Equal(IntentKind.Recommend, reply.Intent);
        Assert.False(reply.IsRedirect);
        Assert.Contains(reply.Titles, title => title.Title == "Inception");
    }

    [Fact]
    public void UnknownTitleSaysItDoesNotKnow()
    {
        var reply = _brain.Reply(new ChatRequest { Message = "tell me about Zarquon's Extremely Fake Film" });

        Assert.False(reply.KnowsAnswer);
        Assert.Contains("don't know", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(reply.Titles);
    }
}
