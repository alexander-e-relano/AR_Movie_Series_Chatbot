using Marquee.Domain.Catalog;

namespace Marquee.Domain.Tests;

public class MoodMapTests
{
    [Theory]
    [InlineData("scary", "Horror")]
    [InlineData("funny", "Comedy")]
    [InlineData("mind-bending", "Science Fiction")]
    [InlineData("cozy", "Romance")]
    [InlineData("epic", "Adventure")]
    [InlineData("feel-good", "Family")]
    [InlineData("sad", "Drama")]
    public void MapsMoodToGenres(string mood, string genre)
    {
        Assert.Contains(genre, MoodMap.GenresFor(mood));
    }

    [Theory]
    [InlineData("I want a feel good movie", "feel-good")]
    [InlineData("something mind-bending", "mind-bending")]
    [InlineData("a cozy night", "cozy")]
    public void FindsMoodPhrase(string text, string mood)
    {
        Assert.Equal(mood, MoodMap.FindIn(text));
    }

    [Fact]
    public void UnknownMoodHasNoGenres()
    {
        Assert.Empty(MoodMap.GenresFor("not-a-mood"));
    }
}
