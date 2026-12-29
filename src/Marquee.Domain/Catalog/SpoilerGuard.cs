using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public static partial class SpoilerGuard
{
    public static bool ContainsCue(string? text) =>
        !string.IsNullOrWhiteSpace(text) && Cue().IsMatch(text);

    public static IReadOnlyList<string> Sentences(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var protectedText = Abbreviation().Replace(text, match => match.Value.Replace(".", "\u0001"));
        protectedText = Initial().Replace(protectedText, match => match.Value.Replace(".", "\u0001"));
        protectedText = Whitespace().Replace(protectedText, " ").Trim();
        return SentenceBoundary()
            .Split(protectedText)
            .Select(Restore)
            .Where(sentence => sentence.Length > 0)
            .ToArray();
    }

    public static (string SafeText, IReadOnlyList<string> SpoilerSentences) Partition(string? text)
    {
        var safe = new List<string>();
        var spoilers = new List<string>();
        foreach (var sentence in Sentences(text))
        {
            if (ContainsCue(sentence))
            {
                spoilers.Add(sentence);
            }
            else
            {
                safe.Add(sentence);
            }
        }

        return (string.Join(' ', safe), spoilers);
    }

    private static string Restore(string sentence) =>
        sentence.Replace('\u0001', '.').Trim();

    [GeneratedRegex(
        @"\b(spoilers?|twist ending|it turns out|turns out (that |to be |he |she |they )|revealed to be|is revealed|was actually|the killer is|the murderer is|dies at the end|died at the end|killed at the end|in the end,? (he|she|they)|was dead (the whole time|all along)|it was all a dream|secretly (the|a|his|her))\b",
        RegexOptions.IgnoreCase)]
    private static partial Regex Cue();

    [GeneratedRegex(@"\b(?:Mr|Mrs|Ms|Dr|Jr|Sr|St|vs|etc|U\.S|U\.K|e\.g|i\.e)\.", RegexOptions.IgnoreCase)]
    private static partial Regex Abbreviation();

    [GeneratedRegex(@"(?<![A-Za-z])[A-Z]\.")]
    private static partial Regex Initial();

    [GeneratedRegex(@"(?<=[.!?])\s+(?=[""“A-Z])")]
    private static partial Regex SentenceBoundary();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
