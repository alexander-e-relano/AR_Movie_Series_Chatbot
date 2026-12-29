using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Tests;

public class CatalogRefreshTests
{
    [Fact]
    public void MergeKeepsExistingTitlesAndDoesNotWipeAKnownRating()
    {
        var kept = Fixture.Title("Kept Classic", year: 1999, rating: "PG", id: "kept-classic");
        var rated = Fixture.Title("Known Rating", year: 2001, rating: "R", id: "known-rating");
        var unrated = Fixture.Title("Was Unrated", year: 2010, rating: "NR", id: "was-unrated");
        var existing = Document(kept, rated, unrated);
        var rebuiltKnown = rated with { ContentRating = "NR", Synopsis = "A rebuilt synopsis from the latest Wikipedia lead, still sourced." };
        var learned = unrated with { ContentRating = "PG-13" };
        var added = Fixture.Title("Brand New", year: 2025, rating: "NC-17", id: "brand-new", genres: ["Thriller"]);

        var merged = CatalogMerge.Merge(existing, [rebuiltKnown, learned, added]);

        Assert.Equal(4, merged.Entries.Length);
        Assert.Contains(merged.Entries, entry => entry.Id == "kept-classic");
        Assert.Equal("R", merged.Entries.Single(entry => entry.Id == "known-rating").ContentRating);
        Assert.Equal(rebuiltKnown.Synopsis, merged.Entries.Single(entry => entry.Id == "known-rating").Synopsis);
        Assert.Equal("PG-13", merged.Entries.Single(entry => entry.Id == "was-unrated").ContentRating);
        Assert.Contains(merged.Entries, entry => entry.Id == "brand-new");
    }

    [Fact]
    public void NewlyAddedAdultTitlesStayBehindTheGate()
    {
        var gentle = Fixture.Title("Gentle Story", year: 2024, rating: "PG", genres: ["Thriller"], id: "gentle-story");
        var existing = Document(gentle);
        var harsh = Fixture.Title("Harsh Story", year: 2025, rating: "R", genres: ["Thriller"], id: "harsh-story", notability: 9000);
        var merged = CatalogMerge.Merge(existing, [harsh]);
        var catalog = new InMemoryTitleCatalog(merged.Entries);
        var engine = new RecommendationEngine(catalog, new SimilarityRanker());

        var hidden = engine.Recommend(new RecommendationQuery { Genres = ["Thriller"] }, 5);
        Assert.DoesNotContain(hidden.Titles, title => title.Id == "harsh-story");
        Assert.Contains(hidden.Titles, title => title.Id == "gentle-story");

        var asked = engine.Recommend(new RecommendationQuery { Genres = ["Thriller"], IncludeAdult = true, Rating = "R" }, 5);
        Assert.Contains(asked.Titles, title => title.Id == "harsh-story");
    }

    private static CatalogDocument Document(params TitleEntry[] entries) => new()
    {
        GeneratedAt = DateTimeOffset.Parse("2026-12-01T00:00:00Z"),
        Entries = entries
    };
}
