using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;

namespace Marquee.Domain.Tests;

public class IntentParserTests
{
    private readonly IntentParser _parser = new();

    [Theory]
    [InlineData("something cozy", "cozy", null)]
    [InlineData("Mind-bending movies", "mind-bending", TitleKind.Movie)]
    [InlineData("a scary series from the 90s", "scary", TitleKind.Series)]
    [InlineData("I want a feel-good show", "feel-good", TitleKind.Series)]
    [InlineData("make me laugh", "funny", null)]
    public void ParsesMoodAndType(string message, string mood, TitleKind? kind)
    {
        var intent = _parser.Parse(message);

        Assert.Equal(IntentKind.Recommend, intent.Kind);
        Assert.Equal(mood, intent.Mood);
        Assert.Equal(kind, intent.Type);
    }

    [Fact]
    public void ParsesGenreYearAndDecade()
    {
        var comedy = _parser.Parse("recommend a comedy");
        Assert.Equal(IntentKind.Recommend, comedy.Kind);
        Assert.Contains("Comedy", comedy.Genres);

        var thriller = _parser.Parse("a 1999 thriller");
        Assert.Equal(IntentKind.Recommend, thriller.Kind);
        Assert.Equal(1999, thriller.Year);
        Assert.Contains("Thriller", thriller.Genres);

        var nineties = _parser.Parse("a 90s movie");
        Assert.Equal(1990, nineties.DecadeStart);
        Assert.Equal(TitleKind.Movie, nineties.Type);

        var twenties = _parser.Parse("a show from the 20s");
        Assert.Equal(2020, twenties.DecadeStart);
        Assert.Equal(TitleKind.Series, twenties.Type);
    }

    [Fact]
    public void ParsesRuntimeAndAdult()
    {
        var runtime = _parser.Parse("something short");
        Assert.Equal(IntentKind.Recommend, runtime.Kind);
        Assert.Equal(RuntimeBand.Short, runtime.Runtime);

        var adult = _parser.Parse("something scary but R-rated");
        Assert.Equal("scary", adult.Mood);
        Assert.True(adult.IncludeAdult);
        Assert.Equal(RuntimeBand.Short, _parser.Parse("under 90 minutes").Runtime);
    }

    [Theory]
    [InlineData("more like The Matrix", IntentKind.MoreLike, "the matrix")]
    [InlineData("movies like inception but short", IntentKind.MoreLike, "inception")]
    [InlineData("tell me about Alien", IntentKind.AboutTitle, "alien")]
    [InlineData("trivia about Breaking Bad", IntentKind.Trivia, "breaking bad")]
    public void ParsesTitleIntents(string message, IntentKind kind, string title)
    {
        var intent = _parser.Parse(message);

        Assert.Equal(kind, intent.Kind);
        Assert.Equal(title, intent.TitleQuery);
    }

    [Fact]
    public void MoreLikeKeepsRuntimeButNotTheTitleAsAMood()
    {
        var intent = _parser.Parse("more like The Dark Knight but short");

        Assert.Equal(IntentKind.MoreLike, intent.Kind);
        Assert.Equal("the dark knight", intent.TitleQuery);
        Assert.Equal(RuntimeBand.Short, intent.Runtime);
        Assert.Null(intent.Mood);
    }

    [Theory]
    [InlineData("random fact", IntentKind.RandomFact)]
    [InlineData("help", IntentKind.Help)]
    [InlineData("hi", IntentKind.Greeting)]
    [InlineData("another", IntentKind.More)]
    public void ParsesUtilityIntents(string message, IntentKind kind)
    {
        Assert.Equal(kind, _parser.Parse(message).Kind);
    }

    [Fact]
    public void BareTitleIsNotAMoodRecommendation()
    {
        var intent = _parser.Parse("The Dark Knight");

        Assert.Equal(IntentKind.AboutTitle, intent.Kind);
        Assert.Equal("the dark knight", intent.TitleQuery);
    }
}
