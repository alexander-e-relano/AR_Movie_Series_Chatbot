using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public static partial class TitleQuery
{
    private static readonly HashSet<string> Filler = new(StringComparer.Ordinal)
    {
        "about", "do", "does", "did", "you", "your", "know", "have", "has", "had", "got", "heard",
        "of", "is", "are", "was", "were", "the", "a", "an", "on", "shelf", "shelves", "stock",
        "available", "please", "me", "tell", "what", "whats", "who", "info", "information",
        "details", "describe", "series", "show", "shows", "movie", "movies", "film", "films",
        "tv", "television", "any", "some", "for", "can", "could", "would", "there", "here",
        "this", "that", "in", "to", "and", "or", "with", "from", "my", "i", "we", "just",
        "really", "maybe", "seen", "heard", "got", "give", "find"
    };

    public static bool IsFiller(string token) => Filler.Contains(token);

    public static string Peel(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }

        var text = Space().Replace(value.Trim(), " ");
        text = Leading().Replace(text, "");
        text = Trailing().Replace(text, "");
        return Space().Replace(text, " ").Trim();
    }

    [GeneratedRegex(@"^(?:(?:please|can you|could you|would you)\s+)?(?:tell me about|what is|what's|whats|what was|who is|who was|who directed|who stars in|who is in|do you know|do you have|have you got|have you heard of|have you seen|info on|information about|details on|describe|is there|show me|is|are)\s+", RegexOptions.IgnoreCase)]
    private static partial Regex Leading();

    [GeneratedRegex(@"\s+(?:about|please|on the shelf|on your shelf|in stock|available)$", RegexOptions.IgnoreCase)]
    private static partial Regex Trailing();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();
}
