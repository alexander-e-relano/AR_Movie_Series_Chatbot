namespace Marquee.Domain.Catalog;

public sealed record TriviaFact
{
    public required string Text { get; init; }

    public required string SourceUrl { get; init; }

    public required string SourceName { get; init; }

    public bool Spoiler { get; init; }
}
