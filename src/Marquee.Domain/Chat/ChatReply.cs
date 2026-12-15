using Marquee.Domain.Catalog;

namespace Marquee.Domain.Chat;

public sealed record ChatReply
{
    public required string Text { get; init; }

    public required IntentKind Intent { get; init; }

    public bool IsRedirect { get; init; }

    public bool KnowsAnswer { get; init; } = true;

    public string? UnresolvedTitle { get; init; }

    public TitleEntry[] Titles { get; init; } = [];

    public TriviaFact[] Facts { get; init; } = [];

    public string? FactTitle { get; init; }

    public string? FactTitleId { get; init; }

    public string? MemeMediaId { get; init; }

    public string? MemeProvider { get; init; }

    public string? MemeAttribution { get; init; }

    public string? MemeAlt { get; init; }

    public bool AdultTitlesHidden { get; init; }
}
