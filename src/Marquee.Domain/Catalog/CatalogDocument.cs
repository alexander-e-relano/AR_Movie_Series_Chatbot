namespace Marquee.Domain.Catalog;

public sealed record CatalogDocument
{
    public required DateTimeOffset GeneratedAt { get; init; }

    public required TitleEntry[] Entries { get; init; }
}
