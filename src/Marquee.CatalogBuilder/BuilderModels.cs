using Marquee.Domain.Catalog;

namespace Marquee.CatalogBuilder;

internal sealed record SeedTitle(string WikipediaTitle, TitleKind Kind, string? CommonName);

internal sealed record WikiPage(
    string RequestedTitle,
    string Title,
    string Extract,
    string Url,
    string? Qid,
    int Length,
    bool Missing);

internal sealed record WdEntity(
    string Id,
    string? Label,
    string[] InstanceOf,
    string[] Genres,
    string[] Directors,
    string[] Writers,
    string[] Cast,
    string[] Creators,
    string[] Composers,
    string[] BasedOn,
    string[] Networks,
    string[] Companies,
    string[] Locations,
    string[] Awards,
    string[] Ratings,
    int[] Years,
    int? RuntimeMinutes,
    int? Seasons,
    long? BoxOfficeUsd,
    string[] Languages)
{
    public IEnumerable<string> ReferencedIds() =>
        InstanceOf.Concat(Genres).Concat(Directors).Concat(Writers).Concat(Cast).Concat(Creators)
            .Concat(Composers).Concat(BasedOn).Concat(Networks).Concat(Companies).Concat(Locations)
            .Concat(Awards).Concat(Ratings).Concat(Languages);
}

internal sealed record MazeShow(
    int Id,
    string Name,
    int? Year,
    int? Runtime,
    int? SeasonCount,
    string[] Genres,
    string? Summary,
    string? ImageUrl,
    string Url,
    string? Language);
