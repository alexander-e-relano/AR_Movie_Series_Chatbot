using Marquee.Domain.Catalog;

namespace Marquee.Domain.Recommend;

public sealed record RecommendationQuery
{
    public TitleKind? Kind { get; init; }

    public string? Mood { get; init; }

    public string[] Genres { get; init; } = [];

    public int? Year { get; init; }

    public int? DecadeStart { get; init; }

    public RuntimeBand? Runtime { get; init; }

    public bool IncludeAdult { get; init; }

    public string? Rating { get; init; }

    public string? Sort { get; init; }

    public string? Text { get; init; }

    public string? Language { get; init; }

    public IReadOnlyList<string> ExcludeIds { get; init; } = [];
}
