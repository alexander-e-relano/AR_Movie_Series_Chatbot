namespace Marquee.Domain.Catalog;

public static class CatalogHygiene
{
    public static CatalogDocument Apply(CatalogDocument document) =>
        document with
        {
            Entries = document.Entries.Select(entry => entry with
            {
                ContentRating = entry.Kind == TitleKind.Series ? null : entry.ContentRating,
                OriginalLanguages = Languages.CleanList(entry.OriginalLanguages)
            }).ToArray()
        };
}
