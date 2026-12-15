using Marquee.Domain.Catalog;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class SimilarityRankerTests
{
    private readonly SimilarityRanker _ranker = new();

    [Fact]
    public void SharedGenresEraAndPeopleOutrankALooseMatch()
    {
        var seed = Fixture.Title("Seed", year: 2010, genres: ["Science Fiction", "Thriller"], people: ["Christopher Nolan"]);
        var close = Fixture.Title("Close", year: 2014, genres: ["Science Fiction", "Thriller"], people: ["Christopher Nolan"], notability: 10);
        var mid = Fixture.Title("Mid", year: 1990, genres: ["Science Fiction"], people: ["Someone Else"], notability: 500);
        var far = Fixture.Title("Far", year: 2010, genres: ["Romance"], people: ["Someone Else"], notability: 900);

        var ranked = _ranker.Rank(seed, [far, mid, close], includeAdult: true, count: 3);

        Assert.Equal("Close", ranked[0].Title);
        Assert.Equal("Far", ranked[^1].Title);
        Assert.True(SimilarityRanker.Score(seed, close) > SimilarityRanker.Score(seed, far));
    }

    [Fact]
    public void ExcludesTheSeedAndAdultTitlesUnlessAsked()
    {
        var seed = Fixture.Title("Seed", genres: ["Horror"]);
        var safe = Fixture.Title("Safe", genres: ["Horror"], rating: "PG-13");
        var adult = Fixture.Title("Adult", genres: ["Horror"], rating: "R", notability: 999);

        var hidden = _ranker.Rank(seed, [seed, safe, adult], includeAdult: false, count: 5);
        Assert.Equal(["Safe"], hidden.Select(title => title.Title).ToArray());

        var shown = _ranker.Rank(seed, [safe, adult], includeAdult: true, count: 5);
        Assert.Contains(shown, title => title.Title == "Adult");
    }

    [Fact]
    public void TheMatrixMatchesTheExactTitleAheadOfTheSequel()
    {
        var entries = new[]
        {
            Fixture.Title("The Matrix Reloaded", id: "the-matrix-reloaded", notability: 800),
            Fixture.Title("The Matrix", id: "the-matrix", notability: 100)
        };

        var best = TitleSearch.FindBest(entries, "the matrix");

        Assert.Equal("the-matrix", best?.Id);
    }
}
