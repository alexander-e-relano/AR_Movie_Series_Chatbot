namespace Marquee.App.Services;

public static class PosterStyle
{
    private static readonly int[] Hues = [12, 24, 38, 198, 168, 262, 332, 18];

    public static int Hue(string title)
    {
        var hash = 17;
        foreach (var character in title)
        {
            hash = unchecked(hash * 31 + character);
        }

        var index = hash == int.MinValue ? 0 : Math.Abs(hash) % Hues.Length;
        return Hues[index];
    }
}
