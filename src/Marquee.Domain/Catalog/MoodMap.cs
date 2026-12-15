using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public sealed record Mood(string Id, string Label, string[] Phrases, string[] Genres);

public static class MoodMap
{
    public static readonly IReadOnlyList<Mood> All =
    [
        new("cozy", "Cozy", ["cozy", "cosy", "hygge", "comfort watch"], [GenreMap.Comedy, GenreMap.Family, GenreMap.Romance, GenreMap.Drama]),
        new("mind-bending", "Mind-bending", ["mind-bending", "mind bending", "mindbending", "cerebral"], [GenreMap.ScienceFiction, GenreMap.Mystery, GenreMap.Thriller]),
        new("scary", "Scary", ["scary", "frightened", "frightening"], [GenreMap.Horror, GenreMap.Thriller]),
        new("feel-good", "Feel-good", ["feel-good", "feel good", "feelgood", "wholesome"], [GenreMap.Comedy, GenreMap.Family, GenreMap.Romance, GenreMap.Animation]),
        new("epic", "Epic", ["epic", "sweeping"], [GenreMap.Adventure, GenreMap.Fantasy, GenreMap.Action, GenreMap.War, GenreMap.History]),
        new("funny", "Funny", ["funny", "hilarious", "make me laugh"], [GenreMap.Comedy]),
        new("romantic", "Romantic", ["romantic", "date night", "love story"], [GenreMap.Romance, GenreMap.Comedy]),
        new("dark", "Dark", ["dark", "bleak"], [GenreMap.Crime, GenreMap.Thriller, GenreMap.Drama, GenreMap.Horror]),
        new("thoughtful", "Thoughtful", ["thoughtful", "reflective", "serious"], [GenreMap.Drama, GenreMap.Documentary, GenreMap.History, GenreMap.Biography]),
        new("thrilling", "Thrilling", ["thrilling", "on the edge of my seat"], [GenreMap.Thriller, GenreMap.Action, GenreMap.Crime, GenreMap.Mystery]),
        new("whimsical", "Whimsical", ["whimsical", "quirky"], [GenreMap.Fantasy, GenreMap.Comedy, GenreMap.Animation, GenreMap.Family]),
        new("nostalgic", "Nostalgic", ["nostalgic", "nostalgia", "throwback"], [GenreMap.Family, GenreMap.Comedy, GenreMap.Adventure, GenreMap.Drama]),
        new("adventurous", "Adventurous", ["adventurous"], [GenreMap.Adventure, GenreMap.Action, GenreMap.Fantasy]),
        new("uplifting", "Uplifting", ["uplifting", "inspirational", "hopeful"], [GenreMap.Comedy, GenreMap.Family, GenreMap.Drama, GenreMap.Sport]),
        new("gritty", "Gritty", ["gritty", "hard-boiled", "hardboiled"], [GenreMap.Crime, GenreMap.Drama, GenreMap.Thriller]),
        new("spooky", "Spooky", ["spooky", "creepy", "eerie"], [GenreMap.Horror, GenreMap.Mystery, GenreMap.Supernatural]),
        new("clever", "Clever", ["clever", "witty"], [GenreMap.Mystery, GenreMap.Comedy, GenreMap.Thriller]),
        new("heartwarming", "Heartwarming", ["heartwarming", "heart-warming"], [GenreMap.Family, GenreMap.Drama, GenreMap.Comedy, GenreMap.Romance]),
        new("sad", "Sad", ["sad", "tearjerker", "make me cry", "cry"], [GenreMap.Drama, GenreMap.History, GenreMap.Biography])
    ];

    public static IReadOnlyList<string> GenresFor(string? moodId)
    {
        if (string.IsNullOrWhiteSpace(moodId))
        {
            return [];
        }

        return All.FirstOrDefault(mood => mood.Id.Equals(moodId, StringComparison.OrdinalIgnoreCase))?.Genres ?? [];
    }

    public static string? LabelFor(string? moodId) =>
        All.FirstOrDefault(mood => mood.Id.Equals(moodId, StringComparison.OrdinalIgnoreCase))?.Label;

    public static string? FindIn(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        Mood? best = null;
        var bestLength = -1;
        foreach (var mood in All)
        {
            foreach (var phrase in mood.Phrases)
            {
                if (phrase.Length <= bestLength || !ContainsPhrase(text, phrase))
                {
                    continue;
                }

                best = mood;
                bestLength = phrase.Length;
            }
        }

        return best?.Id;
    }

    private static bool ContainsPhrase(string text, string phrase) =>
        Regex.IsMatch(text, $@"\b{Regex.Escape(phrase)}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
}
