using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public static partial class TitleSearch
{
    public static TitleEntry? FindBest(IEnumerable<TitleEntry> entries, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        TitleEntry? best = null;
        var bestScore = 0;
        foreach (var entry in entries)
        {
            var score = Score(query, entry);
            if (score < bestScore)
            {
                continue;
            }

            if (score == bestScore && best is not null && entry.Notability <= best.Notability)
            {
                continue;
            }

            best = entry;
            bestScore = score;
        }

        if (bestScore >= 700)
        {
            return best;
        }

        return FindContained(entries, query);
    }

    private static TitleEntry? FindContained(IEnumerable<TitleEntry> entries, string query)
    {
        var tokens = Key(query).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0)
        {
            return null;
        }

        TitleEntry? best = null;
        var bestLength = 0;
        foreach (var entry in entries)
        {
            foreach (var name in Names(entry))
            {
                var nameTokens = Key(name).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (nameTokens.Length == 0 || nameTokens.Length < bestLength)
                {
                    continue;
                }

                if (!ContainsWithFiller(tokens, nameTokens))
                {
                    continue;
                }

                if (nameTokens.Length == bestLength && best is not null && entry.Notability <= best.Notability)
                {
                    continue;
                }

                best = entry;
                bestLength = nameTokens.Length;
            }
        }

        return best;
    }

    private static IEnumerable<string> Names(TitleEntry entry)
    {
        yield return entry.Title;
        foreach (var alias in entry.Aliases)
        {
            yield return alias;
        }
    }

    private static bool ContainsWithFiller(string[] query, string[] name)
    {
        if (name.Length > query.Length)
        {
            return false;
        }

        for (var start = 0; start <= query.Length - name.Length; start++)
        {
            var matched = true;
            for (var index = 0; index < name.Length; index++)
            {
                if (!string.Equals(query[start + index], name[index], StringComparison.Ordinal))
                {
                    matched = false;
                    break;
                }
            }

            if (!matched)
            {
                continue;
            }

            var clean = true;
            for (var index = 0; index < query.Length; index++)
            {
                if (index >= start && index < start + name.Length)
                {
                    continue;
                }

                if (!TitleQuery.IsFiller(query[index]))
                {
                    clean = false;
                    break;
                }
            }

            if (clean)
            {
                return true;
            }
        }

        return false;
    }

    public static int Score(string query, TitleEntry entry)
    {
        var best = ScoreName(query, entry.Title);
        foreach (var alias in entry.Aliases)
        {
            best = Math.Max(best, ScoreName(query, alias));
        }

        return best;
    }

    public static string Key(string value)
    {
        var stripped = Parenthetical().Replace(value, " ");
        var builder = new StringBuilder(stripped.Length);
        foreach (var character in stripped.Normalize(NormalizationForm.FormD))
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        var text = builder.ToString().ToLowerInvariant();
        text = text.Replace('&', ' ');
        text = NonWord().Replace(text, " ");
        text = Article().Replace(text, "");
        return Space().Replace(text, " ").Trim();
    }

    private static int ScoreName(string query, string name)
    {
        var left = Key(query);
        var right = Key(name);
        if (left.Length < 2 || right.Length == 0)
        {
            return 0;
        }

        if (left == right)
        {
            return 1000;
        }

        var leftTokens = left.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var rightTokens = right.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var rightSet = rightTokens.ToHashSet(StringComparer.Ordinal);
        var hits = leftTokens.Count(rightSet.Contains);
        if (hits == leftTokens.Length && StartsWithTokens(rightTokens, leftTokens))
        {
            return 900 - ((rightTokens.Length - leftTokens.Length) * 15);
        }

        if (hits == leftTokens.Length)
        {
            return 760 - ((rightTokens.Length - leftTokens.Length) * 10);
        }

        return hits == 0 ? 0 : (400 * hits) / leftTokens.Length;
    }

    private static bool StartsWithTokens(string[] title, string[] query)
    {
        if (query.Length > title.Length)
        {
            return false;
        }

        for (var i = 0; i < query.Length; i++)
        {
            if (!string.Equals(title[i], query[i], StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    [GeneratedRegex(@"\([^)]*\)")]
    private static partial Regex Parenthetical();

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex NonWord();

    [GeneratedRegex(@"^(the|a|an)\s+")]
    private static partial Regex Article();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();
}
