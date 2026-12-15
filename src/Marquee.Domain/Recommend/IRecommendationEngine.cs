using Marquee.Domain.Catalog;

namespace Marquee.Domain.Recommend;

public interface IRecommendationEngine
{
    RecommendationResult Recommend(RecommendationQuery query, int count = 4);

    IReadOnlyList<TitleEntry> Browse(RecommendationQuery query);

    IReadOnlyList<TitleEntry> MoreLike(TitleEntry seed, RecommendationQuery? constraints, int count = 4);
}
