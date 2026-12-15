using Marquee.Domain.Catalog;

namespace Marquee.App.Services;

public static class TitleText
{
    public static string Meta(TitleEntry entry)
    {
        var bits = new List<string>();
        if (entry.Year >= 1888)
        {
            bits.Add(entry.Year.ToString());
        }

        bits.Add(entry.Kind == TitleKind.Movie ? "Movie" : "Series");
        if (entry.Kind == TitleKind.Series && entry.SeasonCount is int seasons)
        {
            bits.Add(seasons == 1 ? "1 season" : $"{seasons} seasons");
        }

        if (entry.RuntimeMinutes is int minutes)
        {
            bits.Add(entry.Kind == TitleKind.Series ? $"{minutes} min episodes" : $"{minutes} min");
        }

        return string.Join(" · ", bits);
    }

    public static string Href(TitleEntry entry) =>
        entry.Id.StartsWith("tvmaze-", StringComparison.Ordinal)
            ? $"live/{entry.Id["tvmaze-".Length..]}"
            : $"title/{entry.Id}";
}
