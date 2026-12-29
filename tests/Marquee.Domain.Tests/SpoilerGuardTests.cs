using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class SpoilerGuardTests
{
    [Theory]
    [InlineData("Dexter Morgan (Michael C. Hall) is the lead. The series premiered in 2006.", "Michael C. Hall")]
    [InlineData("The books are by J. K. Rowling. They were published in Britain.", "J. K. Rowling")]
    [InlineData("George R. R. Martin wrote the novels. The show followed later.", "George R. R. Martin")]
    [InlineData("Dr. Who is a nickname in the credits. The episode aired later.", "Dr. Who")]
    [InlineData("The story is set in St. Louis. Filming happened nearby.", "St. Louis")]
    [InlineData("Sammy Davis Jr. appears in the cast list. The film opened in June.", "Sammy Davis Jr.")]
    public void InitialsAndAbbreviationsAreNotSentenceBreaks(string text, string kept)
    {
        var sentences = SpoilerGuard.Sentences(text);
        Assert.Contains(sentences, sentence => sentence.Contains(kept, StringComparison.Ordinal));
        Assert.DoesNotContain(sentences, sentence => sentence.EndsWith(" C.", StringComparison.Ordinal) || sentence.EndsWith(" J.", StringComparison.Ordinal) || sentence.EndsWith(" R.", StringComparison.Ordinal));
    }

    [Fact]
    public void SplitsSafeSentencesAndHidesSpoilerCues()
    {
        var (safe, spoilers) = SpoilerGuard.Partition(
            "The U.S. release was in 2010. It turns out he was the killer. The film won four Oscars.");

        Assert.Contains("The U.S. release was in 2010.", safe);
        Assert.Contains("The film won four Oscars.", safe);
        Assert.DoesNotContain("killer", safe, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(spoilers, sentence => sentence.Contains("killer", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void AboutReplyHidesSpoilerFactsUntilReveal()
    {
        var spoiler = new TriviaFact
        {
            Text = "It turns out he was the killer.",
            SourceUrl = "https://en.wikipedia.org/wiki/Example",
            SourceName = "Wikipedia",
            Spoiler = true
        };
        var safe = new TriviaFact
        {
            Text = "The film was released in 2010.",
            SourceUrl = "https://en.wikipedia.org/wiki/Example",
            SourceName = "Wikipedia"
        };
        var title = Fixture.Title(
            "Test Film",
            synopsis: "Test Film follows a thief into a dream and stops before the ending.",
            trivia: [safe, spoiler]);
        var brain = Brain(title);

        var hidden = brain.Reply(new ChatRequest { Message = "tell me about Test Film" });
        Assert.DoesNotContain("killer", hidden.Text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(hidden.Facts, fact => fact.Spoiler);
        Assert.All(hidden.Facts, fact => Assert.False(string.IsNullOrWhiteSpace(fact.SourceUrl)));

        var revealed = brain.Reply(new ChatRequest { Message = "trivia about Test Film", SpoilersRevealed = true });
        Assert.Contains(revealed.Facts, fact => fact.Spoiler && fact.SourceUrl.Contains("wikipedia.org", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void SpoilerSynopsisIsNotSpoken()
    {
        var title = Fixture.Title(
            "Secret Ending",
            synopsis: "It turns out she was the killer at the end.");
        var reply = Brain(title).Reply(new ChatRequest { Message = "tell me about Secret Ending" });

        Assert.DoesNotContain("killer", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("isn't safe", reply.Text, StringComparison.OrdinalIgnoreCase);
    }

    private static RulesChatBrain Brain(params TitleEntry[] titles)
    {
        var catalog = new InMemoryTitleCatalog(titles);
        return new RulesChatBrain(catalog, new RecommendationEngine(catalog, new SimilarityRanker()), new IntentParser());
    }
}
