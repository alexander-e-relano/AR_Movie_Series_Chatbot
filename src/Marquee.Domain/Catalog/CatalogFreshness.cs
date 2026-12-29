namespace Marquee.Domain.Catalog;

public sealed record CatalogFreshness(string RefreshedOn, int Total, int Movies, int Series)
{
    public string Summary =>
        $"{Total} titles · {Movies} movies · {Series} series · refreshed {RefreshedOn}";

    public static CatalogFreshness From(CatalogDocument document)
    {
        var movies = document.Entries.Count(entry => entry.Kind == TitleKind.Movie);
        var series = document.Entries.Count(entry => entry.Kind == TitleKind.Series);
        return new CatalogFreshness(
            document.GeneratedAt.UtcDateTime.ToString("d MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture),
            document.Entries.Length,
            movies,
            series);
    }
}
