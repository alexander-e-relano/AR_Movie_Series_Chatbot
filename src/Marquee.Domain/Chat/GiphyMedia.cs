namespace Marquee.Domain.Chat;

public static class GiphyMedia
{
    public const string Provider = "Giphy";

    public const string None = "None";

    public const string Attribution = "Powered by GIPHY";

    public const string NoClipNote = "No G or PG clip is on file for this line.";

    public static string GifUrl(string id) => $"https://media.giphy.com/media/{id}/giphy.gif";

    public static string PageUrl(string id) => $"https://giphy.com/gifs/{id}";
}
