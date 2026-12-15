using Marquee.Domain.Catalog;

namespace Marquee.Domain.Tests;

public class DisplayTitleTests
{
    [Theory]
    [InlineData("Barbie (film)", "Barbie")]
    [InlineData("Frozen (2013 film)", "Frozen")]
    [InlineData("Blonde (2022 film)", "Blonde")]
    [InlineData("Aladdin (1992 Disney film)", "Aladdin")]
    [InlineData("Gift (South Korean TV series)", "Gift")]
    [InlineData("Alien", "Alien")]
    [InlineData("The Office (UK)", "The Office (UK)")]
    [InlineData("(500) Days of Summer", "(500) Days of Summer")]
    public void StripsWikipediaDisambiguationOnly(string stored, string display)
    {
        Assert.Equal(display, DisplayTitles.Clean(stored));
    }

    [Fact]
    public void CleaningKeepsLinksRatingsAndIds()
    {
        var entry = Fixture.Title("Barbie (film)", id: "barbie-film", rating: "PG-13");
        entry = entry with
        {
            WikipediaUrl = "https://en.wikipedia.org/wiki/Barbie_(film)",
            WikidataUrl = "https://www.wikidata.org/wiki/Q123"
        };
        var cleaned = DisplayTitles.Apply(new CatalogDocument
        {
            GeneratedAt = DateTimeOffset.Parse("2026-12-15T00:00:00Z"),
            Entries = [entry, Fixture.Title("The Office (UK)", id: "the-office-uk", rating: "TV-14")]
        });

        var barbie = cleaned.Entries.Single(item => item.Id == "barbie-film");
        Assert.Equal("Barbie", barbie.Title);
        Assert.Equal("https://en.wikipedia.org/wiki/Barbie_(film)", barbie.WikipediaUrl);
        Assert.Equal("PG-13", barbie.ContentRating);
        Assert.Equal("The Office (UK)", cleaned.Entries.Single(item => item.Id == "the-office-uk").Title);
        Assert.Equal(2, cleaned.Entries.Length);
    }
}
