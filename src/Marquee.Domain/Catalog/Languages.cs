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
        if (text.Length is < 3 or > 40 || !Name().IsMatch(text) || Rejected().IsMatch(text) || Fictional().IsMatch(text))
        {
            return null;
        }

        return text;
    }

    public static string? Stored(string? value)
    {
        var normalized = Normalize(value);
        if (normalized is null)
        {
            return null;
        }

        return ChineseName().IsMatch(normalized) || normalized.EndsWith(" Mandarin", StringComparison.OrdinalIgnoreCase)
            ? "Chinese"
            : normalized;
    }

    public static string[] CleanList(IEnumerable<string>? languages) =>
        (languages ?? [])
            .Select(Stored)
            .Where(name => name is not null)
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

    public static IReadOnlyList<string> Of(TitleEntry entry) => entry.OriginalLanguages ?? [];

    public static string Canonical(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || SignLanguage().IsMatch(name) || Historical().IsMatch(name))
        {
            return name;
        }

        if (ChineseName().IsMatch(name))
        {
            return "Chinese";
        }

        var space = name.LastIndexOf(' ');
        if (space < 0 || space >= name.Length - 1)
        {
            return name;
        }

        var tail = name[(space + 1)..];
        var known = RecognitionNames.FirstOrDefault(candidate => candidate.Equals(tail, StringComparison.OrdinalIgnoreCase));
        var folded = known ?? tail;
        if (folded.Equals("Chinese", StringComparison.OrdinalIgnoreCase) && !ChineseName().IsMatch(name))
        {
            return name;
        }

        return ChineseName().IsMatch(folded) ? "Chinese" : folded;
    }

    public static bool IsEnglish(TitleEntry entry) =>
        Of(entry).Any(name => Canonical(name).Equals(English, StringComparison.OrdinalIgnoreCase));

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

        return Of(entry).Any(name =>
            name.Equals(filter, StringComparison.OrdinalIgnoreCase)
            || Canonical(name).Equals(filter, StringComparison.OrdinalIgnoreCase));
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
                return Canonical(name);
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
                return Canonical(name);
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

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z .'-]*[A-Za-z]$")]
    private static partial Regex Name();

    [GeneratedRegex(@"^(no linguistic content|no value|unknown|undetermined|none|multilingual|n/?a)$", RegexOptions.IgnoreCase)]
    private static partial Regex Rejected();

    [GeneratedRegex(@"\b(international|foreign[ -]language|non-english|non english|not in english)\b", RegexOptions.IgnoreCase)]
    private static partial Regex InternationalPhrase();

    [GeneratedRegex(@"sign language", RegexOptions.IgnoreCase)]
    private static partial Regex SignLanguage();

    [GeneratedRegex(@"^(old|middle) english$", RegexOptions.IgnoreCase)]
    private static partial Regex Historical();

    [GeneratedRegex(@"^(chinese|mandarin|putonghua|mandarin chinese|standard chinese)$", RegexOptions.IgnoreCase)]
    private static partial Regex ChineseName();

    [GeneratedRegex(@"^(parseltongue|klingon)$", RegexOptions.IgnoreCase)]
    private static partial Regex Fictional();
}
