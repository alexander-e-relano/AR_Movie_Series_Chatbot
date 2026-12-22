using Marquee.Domain.Catalog;

namespace Marquee.Domain.Tests;

public class CatalogHygieneTests
{
    [Fact]
    public void SeriesMovieRatingsAreClearedAndDoNotFailValidation()
    {
        var series = Fixture.Title("Fargo", kind: TitleKind.Series, year: 2014, rating: "R", seasons: 5, runtime: 60, id: "fargo");
        var movie = Fixture.Title("Fargo", kind: TitleKind.Movie, year: 1996, rating: "R", id: "fargo-1996-film");
        var dirty = new CatalogDocument
        {
            GeneratedAt = DateTimeOffset.Parse("2026-12-22T00:00:00Z"),
            Entries = [series, movie]
        };

        Assert.Contains(CatalogValidator.ValidateEntry(series), error => error.Contains("series do not carry a content rating", StringComparison.Ordinal));

        var clean = CatalogHygiene.Apply(dirty);
        Assert.Null(clean.Entries.Single(entry => entry.Id == "fargo").ContentRating);
        Assert.Equal("R", clean.Entries.Single(entry => entry.Id == "fargo-1996-film").ContentRating);
        Assert.Empty(CatalogValidator.ValidateEntry(clean.Entries.Single(entry => entry.Id == "fargo")));
    }

    [Fact]
    public void FictionalLanguagesAreDroppedAndChineseNamesAreMerged()
    {
        var entry = Fixture.Title("Hero", id: "hero") with
        {
            OriginalLanguages = ["Mandarin", "Putonghua", "parseltongue", "Chinese"]
        };
        var clean = CatalogHygiene.Apply(new CatalogDocument
        {
            GeneratedAt = DateTimeOffset.Parse("2026-12-22T00:00:00Z"),
            Entries = [entry]
        });

        Assert.Equal(["Chinese"], clean.Entries.Single().OriginalLanguages);
    }

    [Fact]
    public void QuizCapitalizesAReplacedTitleAtTheStartOfASentence()
    {
        var entry = Fixture.Title("Hero", id: "hero");
        var prompt = TriviaQuiz.Redact("Hero was first released in China on 24 October 2002.", entry);
        Assert.Equal("This title was first released in China on 24 October 2002.", prompt);
    }
}
