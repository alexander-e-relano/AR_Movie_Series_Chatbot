namespace Marquee.Domain.Catalog;

public sealed record TitleEntry
{
    public required string Id { get; init; }

    public required string Title { get; init; }

    public required TitleKind Kind { get; init; }

    public required int Year { get; init; }

    public required string[] Genres { get; init; }

    public int? RuntimeMinutes { get; init; }

    public int? SeasonCount { get; init; }

    public string? ContentRating { get; init; }

    public required string Synopsis { get; init; }

    public required string[] People { get; init; }

    public string? PosterUrl { get; init; }

    public required TriviaFact[] Trivia { get; init; }

    public string? WikipediaUrl { get; init; }

    public string? WikidataUrl { get; init; }

    public string? TvmazeUrl { get; init; }

    public bool SynopsisFromWikipedia { get; init; }

    public string[] Aliases { get; init; } = [];

    public string[] OriginalLanguages { get; init; } = [];

    public int Notability { get; init; }
}
