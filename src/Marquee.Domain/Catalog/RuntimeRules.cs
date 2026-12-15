namespace Marquee.Domain.Catalog;

public static class RuntimeRules
{
    public static RuntimeBand? BandFor(TitleEntry title)
    {
        if (title.Kind == TitleKind.Movie)
        {
            if (title.RuntimeMinutes is not int minutes)
            {
                return null;
            }

            if (minutes <= 105)
            {
                return RuntimeBand.Short;
            }

            return minutes <= 135 ? RuntimeBand.Medium : RuntimeBand.Long;
        }

        if (title.RuntimeMinutes is int episode)
        {
            if (episode <= 35)
            {
                return RuntimeBand.Short;
            }

            return episode <= 60 ? RuntimeBand.Medium : RuntimeBand.Long;
        }

        if (title.SeasonCount is int seasons)
        {
            if (seasons <= 1)
            {
                return RuntimeBand.Short;
            }

            return seasons <= 4 ? RuntimeBand.Medium : RuntimeBand.Long;
        }

        return null;
    }

    public static bool Matches(TitleEntry title, RuntimeBand band) => BandFor(title) == band;
}
