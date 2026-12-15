using Marquee.Domain.Catalog;

namespace Marquee.Domain.Tests;

internal static class Fixture
{
    public static TitleEntry Title(
        string title,
        TitleKind kind = TitleKind.Movie,
        int year = 2000,
        string[]? genres = null,
        string[]? people = null,
        string? rating = null,
        int? runtime = 110,
        int? seasons = null,
        int notability = 100,
        string? synopsis = null,
        TriviaFact[]? trivia = null,
        string? id = null)
    {
        return new TitleEntry
        {
            Id = id ?? title.ToLowerInvariant().Replace(' ', '-'),
            Title = title,
            Kind = kind,
            Year = year,
            Genres = genres ?? ["Drama"],
            People = people ?? ["Alex Example"],
            RuntimeMinutes = kind == TitleKind.Movie ? runtime : runtime,
            SeasonCount = seasons,
            ContentRating = rating,
            Synopsis = synopsis ?? $"{title} sets up a premise and leaves the ending on the shelf.",
            Trivia = trivia ??
            [
                new TriviaFact
                {
                    Text = $"{title} was released in {year}.",
                    SourceUrl = "https://en.wikipedia.org/wiki/Example",
                    SourceName = "Wikipedia"
                },
                new TriviaFact
                {
                    Text = "The production was filmed on location.",
                    SourceUrl = "https://www.wikidata.org/wiki/Q1#P915",
                    SourceName = "Wikidata"
                }
            ],
            Notability = notability,
            WikipediaUrl = "https://en.wikipedia.org/wiki/Example"
        };
    }
}
