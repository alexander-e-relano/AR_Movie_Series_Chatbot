using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public static partial class ContentRatings
{
    public static bool IsAdult(string? rating)
    {
        if (string.IsNullOrWhiteSpace(rating))
        {
            return false;
        }

        if (SafeRating().IsMatch(rating))
        {
            return false;
        }

        if (AdultPhrase().IsMatch(rating))
        {
            return true;
        }

        return AdultToken().IsMatch(rating);
    }

    [GeneratedRegex(@"\b(PG-13|PG|TV-Y7|TV-Y|TV-G|TV-PG|TV-14|G)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SafeRating();

    [GeneratedRegex(@"\b(NC-17|TV-MA|R18|X-rated|adults only)\b", RegexOptions.IgnoreCase)]
    private static partial Regex AdultPhrase();

    [GeneratedRegex(@"(?<![A-Za-z0-9])(R|X|18)(?![A-Za-z0-9])", RegexOptions.IgnoreCase)]
    private static partial Regex AdultToken();
}
