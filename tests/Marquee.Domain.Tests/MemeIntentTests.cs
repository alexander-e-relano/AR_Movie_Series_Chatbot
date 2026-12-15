using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class MemeIntentTests
{
    private readonly IntentParser _parser = new();
    private readonly RulesChatBrain _brain;

    public MemeIntentTests()
    {
        var catalog = new InMemoryTitleCatalog(
        [
            Fixture.Title("Inception", genres: ["Science Fiction"], id: "inception"),
            Fixture.Title("Spider-Man", year: 2002, id: "spider-man")
        ]);
        _brain = new RulesChatBrain(catalog, new RecommendationEngine(catalog, new SimilarityRanker()), _parser);
    }

    [Theory]
    [InlineData("meme me")]
    [InlineData("drop a meme")]
    [InlineData("Drop a meme")]
    public void ParsesMemeRequests(string message)
    {
        Assert.Equal(IntentKind.Meme, _parser.Parse(message).Kind);
    }

    [Fact]
    public void ParsesMemeAboutATitle()
    {
        var intent = _parser.Parse("meme about Inception");

        Assert.Equal(IntentKind.Meme, intent.Kind);
        Assert.Equal("inception", intent.TitleQuery);
    }

    [Fact]
    public void MemeReplyAttributesARealLine()
    {
        var reply = _brain.Reply(new ChatRequest
        {
            Message = "drop a meme",
            Random = new Random(2)
        });

        Assert.Equal(IntentKind.Meme, reply.Intent);
        Assert.Contains("—", reply.Text);
        Assert.Contains(MemeBank.All, line => reply.Text.Contains(line.Quote, StringComparison.Ordinal) && reply.Text.Contains(line.Work, StringComparison.Ordinal));
        Assert.DoesNotContain("Rita", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Marlowe", reply.Text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MemeAboutSpiderManUsesTheGoblinLine()
    {
        var reply = _brain.Reply(new ChatRequest { Message = "meme from Spider-Man" });

        Assert.Contains("I'm something of a scientist myself.", reply.Text);
        Assert.Contains("Spider-Man (2002)", reply.Text);
    }

    [Fact]
    public void UnknownWorkDoesNotInventAQuote()
    {
        var reply = _brain.Reply(new ChatRequest { Message = "meme about Zarquon's Fake Film" });

        Assert.Equal(IntentKind.Meme, reply.Intent);
        Assert.Contains("won't invent", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("\"", reply.Text);
    }

    [Fact]
    public void PersonaNameIsMrPoopybutthole()
    {
        Assert.Equal("Mr. Poopybutthole", Persona.Name);
        Assert.Contains(Persona.Name, Persona.Welcome);
        Assert.DoesNotContain("Rita", Persona.Welcome, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Marlowe", Persona.Welcome, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Drop a meme", Persona.Chips);

        var greeting = ReplyTemplates.Greeting("hi");
        Assert.Contains(Persona.Name, greeting);
        Assert.DoesNotContain("Rita", greeting, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(Persona.Name, ReplyTemplates.Help());
    }
}
