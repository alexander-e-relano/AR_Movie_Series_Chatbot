using Marquee.Domain.Catalog;

namespace Marquee.Domain.Tests;

public class TriviaQuizTests
{
    [Fact]
    public void QuizUsesASourcedSpoilerSafeFactAndRealTitles()
    {
        var spoiler = new TriviaFact
        {
            Text = "The ending of Quiet Room reveals the locked door and who was behind it all along.",
            SourceUrl = "https://en.wikipedia.org/wiki/Quiet_Room",
            SourceName = "Wikipedia",
            Spoiler = true
        };
        var safe = new TriviaFact
        {
            Text = "Quiet Room opened in 1998 and was filmed in a small coastal town.",
            SourceUrl = "https://en.wikipedia.org/wiki/Quiet_Room",
            SourceName = "Wikipedia"
        };
        var correct = Fixture.Title("Quiet Room", id: "quiet-room", year: 1998, trivia: [spoiler, safe]);
        var other = Fixture.Title("Other Room", id: "other-room", year: 2001);
        var third = Fixture.Title("Third Room", id: "third-room", year: 2004);
        var round = TriviaQuiz.Create([correct, other, third], new Random(1), includeSpoilers: false, includeAdult: false);

        Assert.NotNull(round);
        Assert.Equal(safe.SourceUrl, round.SourceUrl);
        Assert.Equal(safe.SourceName, round.SourceName);
        Assert.Equal(safe.Text, round.FactText);
        Assert.Equal("quiet-room", round.CorrectId);
        Assert.StartsWith("This title", round.Prompt);
        Assert.DoesNotContain("this title", round.Prompt);
        Assert.DoesNotContain("Quiet Room", round.Prompt);
        Assert.DoesNotContain("locked door", round.Prompt);
        Assert.Contains(round.Choices, choice => choice.Id == "quiet-room");
        Assert.Equal(3, round.Choices.Select(choice => choice.Id).Distinct().Count());
        Assert.All(round.Choices, choice => Assert.Contains(choice.Id, new[] { "quiet-room", "other-room", "third-room" }));
    }

    [Fact]
    public void QuizRefusesWhenEveryFactIsASpoiler()
    {
        var only = Fixture.Title("Secret", id: "secret", trivia:
        [
            new TriviaFact
            {
                Text = "Secret ends when the last witness names the person who did it.",
                SourceUrl = "https://en.wikipedia.org/wiki/Secret",
                SourceName = "Wikipedia",
                Spoiler = true
            }
        ]);
        var neighbor = Fixture.Title("Neighbor", id: "neighbor", trivia: []);
        Assert.Null(TriviaQuiz.Create([only, neighbor], new Random(2), includeSpoilers: false, includeAdult: false));
    }
}
