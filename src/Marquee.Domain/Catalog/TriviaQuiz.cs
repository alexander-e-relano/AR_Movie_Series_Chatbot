using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public sealed record QuizChoice(string Id, string Title, int Year);

public sealed record QuizRound(
    string Prompt,
    string CorrectId,
    string SourceUrl,
    string SourceName,
    string FactText,
    QuizChoice[] Choices);

public static partial class TriviaQuiz
{
    public static QuizRound? Create(
        IReadOnlyList<TitleEntry> entries,
        Random random,
        bool includeSpoilers,
        bool includeAdult,
        ISet<string>? usedKeys = null)
    {
        var pool = entries.Where(entry => includeAdult || !ContentRatings.IsAdult(entry.ContentRating)).ToArray();
        var facts = pool
            .SelectMany(entry => entry.Trivia.Select(fact => (entry, fact)))
            .Where(pair => Usable(pair.fact, includeSpoilers))
            .Where(pair => usedKeys is null || !usedKeys.Contains(Key(pair.entry, pair.fact)))
            .ToArray();
        if (facts.Length == 0 || pool.Length < 2)
        {
            return null;
        }

        Shuffle(facts, random);
        foreach (var (entry, fact) in facts)
        {
            var prompt = Redact(fact.Text, entry);
            if (prompt.Length < 40)
            {
                continue;
            }

            var distractors = pool.Where(candidate => !candidate.Id.Equals(entry.Id, StringComparison.OrdinalIgnoreCase)).ToArray();
            Shuffle(distractors, random);
            var choices = distractors.Take(3).Append(entry)
                .Select(candidate => new QuizChoice(candidate.Id, candidate.Title, candidate.Year))
                .ToArray();
            Shuffle(choices, random);
            return new QuizRound(prompt, entry.Id, fact.SourceUrl, fact.SourceName, fact.Text, choices);
        }

        return null;
    }

    public static string Key(TitleEntry entry, TriviaFact fact) => entry.Id + "\n" + fact.Text;

    public static string Redact(string fact, TitleEntry entry)
    {
        var text = fact;
        foreach (var name in new[] { entry.Title }.Concat(entry.Aliases ?? []).OrderByDescending(name => name.Length))
        {
            if (name.Length < 4)
            {
                continue;
            }

            text = Regex.Replace(text, $@"\b{Regex.Escape(name)}\b", "this title", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        return CapitalizeSentences(text.Trim());
    }

    private static string CapitalizeSentences(string text)
    {
        if (text.StartsWith("this title", StringComparison.Ordinal))
        {
            text = "This title" + text["this title".Length..];
        }

        return SentenceStart().Replace(text, match => match.Groups[1].Value + "This title");
    }

    [GeneratedRegex(@"([.!?]\s+)this title")]
    private static partial Regex SentenceStart();

    private static bool Usable(TriviaFact fact, bool includeSpoilers)
    {
        if (fact.Spoiler && !includeSpoilers)
        {
            return false;
        }

        return fact.Text.Trim().Length >= 40
            && fact.SourceUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(fact.SourceName);
    }

    private static void Shuffle<T>(T[] items, Random random)
    {
        for (var index = items.Length - 1; index > 0; index--)
        {
            var swap = random.Next(index + 1);
            (items[index], items[swap]) = (items[swap], items[index]);
        }
    }
}
