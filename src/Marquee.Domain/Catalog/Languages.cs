using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public static partial class Languages
{
    public const string English = "English";

    public const string International = "International";

    public static readonly string[] RecognitionNames =
    [
        "Standard Taiwanese Mandarin", "Singaporean Mandarin", "Mandarin Chinese", "Japanese Sign Language",
        "Standard Chinese", "Singaporean Hokkien", "Taiwanese Hokkien", "American English", "Yue Chinese",
        "Mandarin", "Chinese", "Cantonese", "Putonghua", "Korean", "Japanese", "French",
        "Spanish", "German", "Italian", "Hindi", "Swedish", "Danish", "Norwegian", "Portuguese",
        "Russian", "Arabic", "Polish", "Dutch", "Turkish", "Thai", "Hebrew", "Greek", "Czech",
        "Hungarian", "Finnish", "Romanian", "Indonesian", "Malay", "Vietnamese", "Persian", "Farsi",
        "Ukrainian", "Bulgarian", "Serbian", "Croatian", "Tamil", "Telugu", "Bengali", "Punjabi",
        "Urdu", "Icelandic", "Catalan", "Latin", "Yiddish", "Afrikaans", "Swahili", "Tagalog",
        "Filipino", "Irish", "Welsh", "Georgian", "Armenian", "Kurdish", "Marathi", "Malayalam",
        "Kannada", "Nepali", "Mongolian", "Tibetan", "Basque", "Galician", "Esperanto",
        "Hawaiian", "Rajasthani", "Bhojpuri", "Mixtec", "Sicilian", "Egyptian", "English"
    ];

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var text = Space().Replace(value.Trim(), " ");
        if (text.Length is < 3 or > 40 || !Name().IsMatch(text) || Rejected().IsMatch(text))
        {
            return null;
        }

        return text;
    }

    public static IReadOnlyList<string> Of(TitleEntry entry) => entry.OriginalLanguages ?? [];

    public static bool IsEnglish(TitleEntry entry) =>
        Of(entry).Any(name => name.Equals(English, StringComparison.OrdinalIgnoreCase)
            || name.EndsWith(" English", StringComparison.OrdinalIgnoreCase));

    public static bool IsInternational(TitleEntry entry) =>
        Of(entry).Count > 0 && !IsEnglish(entry);

    public static bool Matches(TitleEntry entry, string? filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
        {
            return true;
        }

        if (filter.Equals(English, StringComparison.OrdinalIgnoreCase))
        {
            return IsEnglish(entry);
        }

        if (filter.Equals(International, StringComparison.OrdinalIgnoreCase))
        {
            return IsInternational(entry);
        }

        return Of(entry).Any(name => SameName(name, filter));
    }

    public static string? Mention(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (InternationalPhrase().IsMatch(text))
        {
            return International;
        }

        foreach (var name in RecognitionNames.OrderByDescending(name => name.Length))
        {
            if (Regex.IsMatch(text, $@"\b{Regex.Escape(name)}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                return name;
            }
        }

        return null;
    }

    public static string? Mention(string? text, IEnumerable<string> shelfNames)
    {
        var known = Mention(text);
        if (known is not null || string.IsNullOrWhiteSpace(text))
        {
            return known;
        }

        foreach (var name in shelfNames.Where(name => Normalize(name) is not null).Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(name => name.Length))
        {
            if (Regex.IsMatch(text, $@"\b{Regex.Escape(name)}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                return name;
            }
        }

        return null;
    }

    public static string Strip(string text, IEnumerable<string>? extra = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        var stripped = InternationalPhrase().Replace(text, " ");
        var names = RecognitionNames.Concat(extra ?? []).OrderByDescending(name => name.Length);
        foreach (var name in names)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            stripped = Regex.Replace(stripped, $@"\b{Regex.Escape(name)}\b", " ", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        return Space().Replace(stripped, " ").Trim();
    }

    private static bool SameName(string catalog, string requested) =>
        catalog.Equals(requested, StringComparison.OrdinalIgnoreCase)
        || Regex.IsMatch(catalog, $@"\b{Regex.Escape(requested)}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z .'-]*[A-Za-z]$")]
    private static partial Regex Name();

    [GeneratedRegex(@"^(no linguistic content|no value|unknown|undetermined|none|multilingual|n/?a)$", RegexOptions.IgnoreCase)]
    private static partial Regex Rejected();

    [GeneratedRegex(@"\b(international|foreign[ -]language|non-english|non english|not in english)\b", RegexOptions.IgnoreCase)]
    private static partial Regex InternationalPhrase();
}
