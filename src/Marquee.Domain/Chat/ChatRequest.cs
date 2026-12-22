namespace Marquee.Domain.Chat;

public sealed record ChatRequest
{
    public required string Message { get; init; }

    public bool SpoilersRevealed { get; init; }

    public bool IncludeAdult { get; init; }

    public IReadOnlyList<string> ShownTitleIds { get; init; } = [];

    public IReadOnlyList<string> WatchlistIds { get; init; } = [];

    public Random? Random { get; init; }
}
