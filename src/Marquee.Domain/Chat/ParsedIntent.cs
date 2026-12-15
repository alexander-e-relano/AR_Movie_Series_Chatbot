using Marquee.Domain.Catalog;

namespace Marquee.Domain.Chat;

public sealed record ParsedIntent
{
    public required IntentKind Kind { get; init; }

    public string? TitleQuery { get; init; }

    public string? Mood { get; init; }

    public string[] Genres { get; init; } = [];

    public TitleKind? Type { get; init; }

    public int? Year { get; init; }

    public int? DecadeStart { get; init; }

    public RuntimeBand? Runtime { get; init; }

    public string? Rating { get; init; }

    public string? Language { get; init; }

    public bool IncludeAdult { get; init; }
}
