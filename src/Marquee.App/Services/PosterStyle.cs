namespace Marquee.App.Services;

public static class PosterStyle
{
    public static string Tone(string title)
    {
        var hash = 17;
        foreach (var character in title)
        {
            hash = unchecked(hash * 31 + character);
        }

        var step = hash == int.MinValue ? 0 : Math.Abs(hash) % 5;
        return (0.86 + (step * 0.06)).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }
}
