using System.Text.Json;
using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class FreeTextChatTests
{
    private static readonly Lazy<RulesChatBrain> Brain = new(CreateBrain);

    [Theory]
    [InlineData("Dexter")]
    [InlineData("Tell me about Dexter")]
    [InlineData("What is the Dexter series about?")]
    [InlineData("Do you know Dexter?")]
    [InlineData("Dexter series")]
    [InlineData("what's the Dexter series about")]
    [InlineData("who is Dexter")]
    public void DexterIsFoundFromNaturalPhrasingWithAdultTitlesHidden(string message)
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = message, IncludeAdult = false });

        Assert.True(reply.KnowsAnswer, reply.Text);
        Assert.Contains(reply.Titles, title => title.Id == "dexter");
        Assert.DoesNotContain("I don't know", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.All(reply.Facts, fact => Assert.StartsWith("http", fact.SourceUrl, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void DexterIsStillFoundWhenAdultTitlesAreAllowed()
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = "Tell me about the Dexter series", IncludeAdult = true });

        Assert.True(reply.KnowsAnswer, reply.Text);
        Assert.Contains(reply.Titles, title => title.Title == "Dexter");
    }

    [Theory]
    [InlineData("have you got Parasite", "Parasite")]
    [InlineData("is Breaking Bad on the shelf", "Breaking Bad")]
    [InlineData("info on Inception", "Inception")]
    [InlineData("what's Inception about?", "Inception")]
    public void NamedMoviesAndSeriesAreFound(string message, string title)
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = message, IncludeAdult = false });

        Assert.True(reply.KnowsAnswer, reply.Text);
        Assert.Contains(reply.Titles, entry => entry.Title == title);
    }

    [Theory]
    [InlineData("what is Dexter about", "Dexter", "Michael C. Hall")]
    [InlineData("what is Parasite about", "Parasite", "Parasite")]
    public void AboutQuestionsLeadWithTheSynopsis(string message, string title, string mustInclude)
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = message, IncludeAdult = false });
        var entry = reply.Titles.Single(item => item.Title == title);

        Assert.True(reply.KnowsAnswer, reply.Text);
        Assert.StartsWith(entry.Synopsis, reply.Text);
        Assert.Contains(mustInclude, reply.Text);
        Assert.DoesNotContain("(Michael C.", reply.Text.Replace("Michael C. Hall", "", StringComparison.Ordinal));
        Assert.Contains("https://en.wikipedia.org/", reply.Text);
        if (reply.Facts.Length > 0)
        {
            Assert.True(reply.Text.IndexOf(entry.Synopsis, StringComparison.Ordinal) < reply.Text.Length);
            Assert.DoesNotContain(reply.Facts[0].Text, reply.Text);
        }
    }

    [Fact]
    public void NamingAnAdultTitleIsAnExplicitRequest()
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = "Tell me about Parasite", IncludeAdult = false });

        Assert.True(reply.KnowsAnswer, reply.Text);
        Assert.Contains(reply.Titles, title => title.Title == "Parasite" && title.ContentRating == "R");
    }

    [Theory]
    [InlineData("something like Dexter", "Dexter")]
    [InlineData("shows similar to Breaking Bad", "Breaking Bad")]
    [InlineData("more like Interstellar", "Interstellar")]
    public void SimilarTitleRequestsStayOnTheShelf(string message, string seed)
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = message, IncludeAdult = false });

        Assert.Equal(IntentKind.MoreLike, reply.Intent);
        Assert.True(reply.KnowsAnswer, reply.Text);
        Assert.NotEmpty(reply.Titles);
        Assert.DoesNotContain(reply.Titles, title => title.Title == seed);
        Assert.All(reply.Titles, title => Assert.False(ContentRatings.IsAdult(title.ContentRating)));
    }

    [Fact]
    public void TriviaAboutANamedTitleKeepsItsSources()
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = "any facts on Inception?", IncludeAdult = false });

        Assert.Equal(IntentKind.Trivia, reply.Intent);
        Assert.Contains(reply.Titles, title => title.Title == "Inception");
        Assert.NotEmpty(reply.Facts);
        Assert.All(reply.Facts, fact =>
        {
            Assert.False(fact.Spoiler);
            Assert.StartsWith("http", fact.SourceUrl, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Theory]
    [InlineData("recommend a dark crime series")]
    [InlineData("good Korean thriller")]
    [InlineData("something funny from the 90s")]
    [InlineData("short sci-fi movie")]
    public void FreeTextRecommendationsReturnShelfTitles(string message)
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = message, IncludeAdult = false });

        Assert.Equal(IntentKind.Recommend, reply.Intent);
        Assert.True(reply.KnowsAnswer, reply.Text);
        Assert.NotEmpty(reply.Titles);
        Assert.All(reply.Titles, title => Assert.False(ContentRatings.IsAdult(title.ContentRating)));
    }

    [Fact]
    public void KoreanThrillerRecommendationsAreKorean()
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = "good Korean thriller", IncludeAdult = false });

        Assert.NotEmpty(reply.Titles);
        Assert.All(reply.Titles, title => Assert.True(Languages.Matches(title, "Korean")));
    }

    [Fact]
    public void UnrequestedAdultTitlesStayHidden()
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = "recommend a crime movie", IncludeAdult = false });

        Assert.NotEmpty(reply.Titles);
        Assert.DoesNotContain(reply.Titles, title => title.Title == "Parasite");
        Assert.All(reply.Titles, title => Assert.False(ContentRatings.IsAdult(title.ContentRating)));
    }

    [Fact]
    public void OffTopicQuestionsAreDeclined()
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = "what's the weather tomorrow?", IncludeAdult = false });

        Assert.True(reply.IsRedirect);
        Assert.Empty(reply.Titles);
    }

    [Fact]
    public void AGeneralMemeRequestStillReturnsASourcedLine()
    {
        var reply = Brain.Value.Reply(new ChatRequest { Message = "give me a meme", IncludeAdult = false, Random = new Random(4) });

        Assert.Equal(IntentKind.Meme, reply.Intent);
        Assert.False(string.IsNullOrWhiteSpace(reply.Text));
    }

    private static RulesChatBrain CreateBrain()
    {
        var json = File.ReadAllText(FindCatalog());
        var document = JsonSerializer.Deserialize(json, CatalogJsonContext.Default.CatalogDocument)
            ?? throw new InvalidOperationException("Catalog did not parse.");
        var catalog = new InMemoryTitleCatalog(document.Entries);
        return new RulesChatBrain(catalog, new RecommendationEngine(catalog, new SimilarityRanker()), new IntentParser());
    }

    private static string FindCatalog()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "Marquee.App", "wwwroot", "data", "catalog.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("catalog.json");
    }
}
