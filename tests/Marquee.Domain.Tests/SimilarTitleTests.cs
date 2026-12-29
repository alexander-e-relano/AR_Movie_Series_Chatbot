using Marquee.Domain.Catalog;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class SimilarTitleTests
{
    [Fact]
    public void SimilarTitlesPreferSharedGenreMoodAndEraAndStayDeterministic()
    {
        var seed = Fixture.Title("Seed Thriller", year: 2019, genres: ["Thriller", "Crime"], rating: "PG-13", id: "seed", notability: 10);
        var close = Fixture.Title("Close Thriller", year: 2018, genres: ["Thriller", "Crime"], rating: "PG-13", id: "close", notability: 20);
        var sameEra = Fixture.Title("Same Era Drama", year: 2019, genres: ["Drama"], rating: "PG", id: "same-era", notability: 90);
        var old = Fixture.Title("Old Comedy", year: 1970, genres: ["Comedy"], rating: "PG", id: "old", notability: 80);
        var adult = Fixture.Title("Adult Thriller", year: 2019, genres: ["Thriller", "Crime"], rating: "R", id: "adult", notability: 99);
        var catalog = new[] { seed, close, sameEra, old, adult };

        var first = SimilarTitles.For(seed, catalog, includeAdult: false, 3);
        var second = SimilarTitles.For(seed, catalog, includeAdult: false, 3);

        Assert.Equal(3, first.Count);
        Assert.Equal(first.Select(entry => entry.Id), second.Select(entry => entry.Id));
        Assert.Equal("close", first[0].Id);
        Assert.DoesNotContain(first, entry => entry.Id == "adult");
        Assert.DoesNotContain(first, entry => entry.Id == "seed");
        Assert.All(first, entry => Assert.Contains(entry.Id, catalog.Select(item => item.Id)));

        var withAdult = SimilarTitles.For(seed, catalog, includeAdult: true, 3);
        Assert.Contains(withAdult, entry => entry.Id == "adult");
    }

    [Fact]
    public void TitleLookupFindsAStableSlugAndMissesAnUnknownOne()
    {
        var parasite = Fixture.Title("Parasite", year: 2019, rating: "R", id: "parasite-2019-film");
        var catalog = new InMemoryTitleCatalog([parasite]);

        Assert.Equal("Parasite", catalog.FindById("parasite-2019-film")?.Title);
        Assert.Null(catalog.FindById("not-on-the-shelf"));
    }

    [Fact]
    public void CatalogFreshnessFormatsTheRefreshDateAndCounts()
    {
        var document = new CatalogDocument
        {
            GeneratedAt = DateTimeOffset.Parse("2026-12-29T01:37:00Z"),
            Entries =
            [
                Fixture.Title("A Movie", rating: "PG", id: "a-movie"),
                Fixture.Title("A Series", kind: TitleKind.Series, seasons: 2, id: "a-series")
            ]
        };

        var freshness = CatalogFreshness.From(document);
        Assert.Equal("29 December 2026", freshness.RefreshedOn);
        Assert.Equal(2, freshness.Total);
        Assert.Equal(1, freshness.Movies);
        Assert.Equal(1, freshness.Series);
        Assert.Contains("29 December 2026", freshness.Summary);
        Assert.Contains("2 titles", freshness.Summary);
    }

    [Fact]
    public void MoodsForATitleStayTiedToItsPrimaryGenres()
    {
        var parasite = Fixture.Title("Parasite", year: 2019, genres: ["Comedy", "Drama", "Thriller"], rating: "R", id: "parasite-2019-film");
        var moods = SimilarTitles.MoodsFor(parasite);

        Assert.NotEmpty(moods);
        Assert.True(moods.Count <= 4);
        Assert.Contains("Funny", moods);
        Assert.DoesNotContain("Epic", moods);
    }
}
