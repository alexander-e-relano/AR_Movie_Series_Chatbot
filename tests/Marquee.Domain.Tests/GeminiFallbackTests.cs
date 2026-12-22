using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;

namespace Marquee.Domain.Tests;

public class GeminiFallbackTests
{
    [Fact]
    public void MissingKeyNeverCallsTheModel()
    {
        var rules = Sample();

        Assert.True(GeminiGate.ShouldSkipRemote(null, rules));
        Assert.True(GeminiGate.ShouldSkipRemote("  ", rules));
        Assert.True(GeminiGate.ShouldFallBack(null, 200, "{\"candidates\":[]}"));
    }

    [Theory]
    [InlineData(429, "{\"error\":{\"status\":\"RESOURCE_EXHAUSTED\",\"message\":\"Quota exceeded\"}}")]
    [InlineData(200, "{\"error\":{\"message\":\"quota\"}}")]
    [InlineData(503, "unavailable")]
    [InlineData(401, "{\"error\":{\"status\":\"UNAUTHENTICATED\",\"message\":\"API key not valid\"}}")]
    [InlineData(403, "{\"error\":{\"status\":\"PERMISSION_DENIED\",\"message\":\"Requests from this referrer are blocked.\"}}")]
    public void QuotaAndErrorsFallBackToRules(int status, string body)
    {
        Assert.True(GeminiGate.ShouldFallBack("test-key", status, body));
    }

    [Fact]
    public void AGroundedReplyCanReplaceOnlyTheProse()
    {
        var rules = Sample();
        var body = """
            {"candidates":[{"content":{"parts":[{"text":"Ooh-wee. Kept Classic (1999) is the one I'd hand you. Content rating: PG."}]}}]}
            """;

        Assert.False(GeminiGate.ShouldFallBack("test-key", 200, body));
        var prose = GeminiGate.ReadCandidate(body);
        Assert.True(GeminiGate.IsGrounded(prose, rules));
    }

    [Fact]
    public void InventedQuotesAndLinksAreRejected()
    {
        var rules = Sample();

        Assert.False(GeminiGate.IsGrounded("He also said \"this quote was never sourced anywhere\".", rules));
        Assert.False(GeminiGate.IsGrounded("Read more at https://example.com/invented.", rules));
        Assert.False(GeminiGate.IsGrounded("Ooh wee! Let me pull the case for *", rules));
        Assert.Null(GeminiGate.ReadCandidate("{\"error\":{\"status\":\"RESOURCE_EXHAUSTED\"}}"));
        Assert.Null(GeminiGate.ReadCandidate("""{"candidates":[{"finishReason":"MAX_TOKENS","content":{"parts":[{"text":"Ooh wee! Let me pull the case for *"}]}}]}"""));
        Assert.Equal("now there's a fascinating study of Parasite.", GeminiGate.StripEmphasis("now *there's* a fascinating study of **Parasite**."));
        Assert.Equal("now there's a fascinating study of Parasite.", GeminiGate.ReadCandidate("""{"candidates":[{"content":{"parts":[{"text":"now *there's* a fascinating study of **Parasite**."}]}}]}"""));
    }

    private static ChatReply Sample() => new()
    {
        Intent = IntentKind.Recommend,
        KnowsAnswer = true,
        Text = "Ooh-wee. Kept Classic (1999) is on the shelf. Content rating: PG.",
        Titles =
        [
            new TitleEntry
            {
                Id = "kept-classic",
                Title = "Kept Classic",
                Kind = TitleKind.Movie,
                Year = 1999,
                Genres = ["Drama"],
                Synopsis = "Kept Classic sets up a premise and leaves the ending on the shelf.",
                People = ["Alex Example"],
                Trivia = [],
                ContentRating = "PG"
            }
        ]
    };
}
