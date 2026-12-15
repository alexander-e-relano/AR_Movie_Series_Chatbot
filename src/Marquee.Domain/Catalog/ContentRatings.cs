using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public static partial class ContentRatings
{
    public static string Label(string? rating) => Canonical(rating) switch
    {
        "NR" => "Not Rated (NR)",
        null => "",
        var known => known
    };

    public static int Rank(string? rating) => Canonical(rating) switch
    {
        "G" or "TV-Y" => 1,
        "PG" or "TV-Y7" => 2,
        "PG-13" or "TV-G" => 3,
        "R" or "TV-PG" => 4,
        "NC-17" or "TV-14" => 5,
        "TV-MA" => 6,
        "NR" => 7,
        _ => 0
    };

    public static bool IsMpaOrNr(string? rating) =>
        Canonical(rating) is "G" or "PG" or "PG-13" or "R" or "NC-17" or "NR";

    public static bool IsTelevision(string? rating) =>
        Canonical(rating) is "TV-Y" or "TV-Y7" or "TV-G" or "TV-PG" or "TV-14" or "TV-MA";

    public static string? FindIn(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (Unrated().IsMatch(text))
        {
            return "NR";
        }

        if (Pg13().IsMatch(text))
        {
            return "PG-13";
        }

        if (Nc17().IsMatch(text))
        {
            return "NC-17";
        }

        if (TvY7().IsMatch(text))
        {
            return "TV-Y7";
        }

        if (TvMa().IsMatch(text))
        {
            return "TV-MA";
        }

        if (Tv14().IsMatch(text))
        {
            return "TV-14";
        }

        if (TvPg().IsMatch(text))
        {
            return "TV-PG";
        }

        if (TvG().IsMatch(text))
        {
            return "TV-G";
        }

        if (TvY().IsMatch(text))
        {
            return "TV-Y";
        }

        if (RatedR().IsMatch(text))
        {
            return "R";
        }

        if (Pg().IsMatch(text))
        {
            return "PG";
        }

        if (Gee().IsMatch(text))
        {
            return "G";
        }

        return null;
    }

    public static string? Canonical(string? rating)
    {
        if (string.IsNullOrWhiteSpace(rating))
        {
            return null;
        }

        return FindIn(rating) ?? (rating.Trim().Equals("NR", StringComparison.OrdinalIgnoreCase) ? "NR" : null);
    }

    public static bool Matches(string? entryRating, string? requested)
    {
        var left = Canonical(entryRating);
        var right = Canonical(requested);
        return left is not null && left == right;
    }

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

    [GeneratedRegex(@"\b(unrated|not rated|nr)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Unrated();

    [GeneratedRegex(@"\bPG-13\b", RegexOptions.IgnoreCase)]
    private static partial Regex Pg13();

    [GeneratedRegex(@"\bNC-17\b", RegexOptions.IgnoreCase)]
    private static partial Regex Nc17();

    [GeneratedRegex(@"\bTV-Y7\b", RegexOptions.IgnoreCase)]
    private static partial Regex TvY7();

    [GeneratedRegex(@"\bTV-MA\b", RegexOptions.IgnoreCase)]
    private static partial Regex TvMa();

    [GeneratedRegex(@"\bTV-14\b", RegexOptions.IgnoreCase)]
    private static partial Regex Tv14();

    [GeneratedRegex(@"\bTV-PG\b", RegexOptions.IgnoreCase)]
    private static partial Regex TvPg();

    [GeneratedRegex(@"\bTV-G\b", RegexOptions.IgnoreCase)]
    private static partial Regex TvG();

    [GeneratedRegex(@"\bTV-Y\b", RegexOptions.IgnoreCase)]
    private static partial Regex TvY();

    [GeneratedRegex(@"\b(r-rated|rated\s+r|R)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RatedR();

    [GeneratedRegex(@"\bPG\b", RegexOptions.IgnoreCase)]
    private static partial Regex Pg();

    [GeneratedRegex(@"\bG\b", RegexOptions.IgnoreCase)]
    private static partial Regex Gee();

    [GeneratedRegex(@"\b(PG-13|PG|TV-Y7|TV-Y|TV-G|TV-PG|TV-14|G|NR)\b", RegexOptions.IgnoreCase)]
    private static partial Regex SafeRating();

    [GeneratedRegex(@"\b(NC-17|TV-MA|R18|X-rated|adults only)\b", RegexOptions.IgnoreCase)]
    private static partial Regex AdultPhrase();

    [GeneratedRegex(@"(?<![A-Za-z0-9])(R|X|18)(?![A-Za-z0-9])", RegexOptions.IgnoreCase)]
    private static partial Regex AdultToken();
}
