using Marquee.Domain.Catalog;

namespace Marquee.App.Services;

public sealed class ChatTurn
{
    public required string Role { get; init; }

    public required string Text { get; init; }

    public TitleEntry[] Titles { get; init; } = [];

    public TriviaFact[] Facts { get; init; } = [];

    public bool IsRedirect { get; init; }

    public string? FactTitle { get; init; }

    public string? FactTitleId { get; init; }

    public string? MemeMediaId { get; init; }

    public string? MemeProvider { get; init; }

    public string? MemeAttribution { get; init; }

    public string? MemeAlt { get; init; }
}
