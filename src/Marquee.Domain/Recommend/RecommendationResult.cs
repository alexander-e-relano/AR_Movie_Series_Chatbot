using Marquee.Domain.Catalog;

namespace Marquee.Domain.Recommend;

public sealed record RecommendationResult(
    IReadOnlyList<TitleEntry> Titles,
    bool AdultTitlesHidden);
