using Marquee.Domain.Catalog;

namespace Marquee.Domain.Chat;

public static class ReplyTemplates
{
    public static string Pick(string seed, params string[] options)
    {
        if (options.Length == 0)
        {
            return "";
        }

        var hash = 23;
        foreach (var character in seed)
        {
            hash = unchecked(hash * 31 + character);
        }

        var index = (hash & 0x7fffffff) % options.Length;
        return options[index];
    }

    public static string Redirect(string seed) => Pick(
        seed,
        "That's outside the aisles I keep. I only do movies and TV — give me a mood, a genre, or a title.",
        "I only do movies and shows. Want something cozy, or a little bite?",
        "Wrong shelf, friend. I only do movies and TV — ask me what to watch.");

    public static string UnknownTitle(string seed) => Pick(
        seed,
        "I don't know that one. If it isn't on my shelf, I won't guess.",
        "I don't know that title. My shelf is curated, not infinite — try another, or give me a mood.");

    public static string NoMatch(string seed) => Pick(
        seed,
        "I don't know a title that fits all of that. Loosen the year or the runtime and ask again.",
        "Nothing on the shelf matches. I don't know a fit — try a wider mood.");

    public static string LiveSeries(string title) =>
        $"That's not on my shelf, but TVmaze has {title}. I don't have sourced trivia for it, and I won't invent any.";

    public static string Recommend(string seed, string? mood, bool adultHidden)
    {
        var moodLabel = MoodMap.LabelFor(mood);
        var opener = moodLabel is null
            ? Pick(seed,
                "Pull up a stool. Here's what I'd hand you.",
                "Oh, I've got a stack for that.",
                "If you trust the night clerk, start here.")
            : Pick(seed,
                $"{moodLabel}, huh? I'd walk you to that aisle.",
                $"You want {moodLabel.ToLowerInvariant()}. I know the shelf.",
                $"{moodLabel} it is. These are the ones I'd actually rent you.");
        return adultHidden
            ? opener + " I left the R-rated and TV-MA titles in the back room. Ask if you want those."
            : opener;
    }

    public static string MoreLike(string seed, string title) => Pick(
        seed,
        $"If {title} is the one you keep rewinding, the shelf next to it looks like this.",
        $"You liked {title}. I'd point you here next.",
        $"{title} has neighbors. These are the closest ones I carry.");

    public static string About(string seed, TitleEntry title, string synopsis)
    {
        var ratingLabel = ContentRatings.Label(title.ContentRating);
        var rating = ratingLabel.Length == 0 ? "" : $" Content rating: {ratingLabel}.";
        var opener = Pick(
            seed,
            $"Let me pull the case.",
            $"I've seen this one go out the door a lot.",
            $"Here's the card on the box.");
        var source = string.IsNullOrWhiteSpace(title.WikipediaUrl) ? "" : $" Source: {title.WikipediaUrl}";
        return $"{synopsis} {opener} {title.Title} ({title.Year}).{rating}{source}".Trim();
    }

    public static string TriviaIntro(string seed, string title) => Pick(
        seed,
        $"Did you know this about {title}? I only say what I can source.",
        $"Trivia on {title} — and the link is right under each one.",
        $"A few notes on {title}. If it isn't sourced, I don't know it.");

    public static string RandomIntro(string seed) => Pick(
        seed,
        "Did you know? I'll put the source under it.",
        "Here's one from the shelf. The link is the receipt.",
        "Pull up a stool. This one I can stand behind.");

    public static string Help() =>
        "I'm Mr. Poopybutthole. Ask me for a mood (cozy, scary, mind-bending), a genre, a language (Korean movies, something international), a movie or a series, a decade, or something short. " +
        "Say more like a title, tell me about a title, trivia about a title, or drop a meme. " +
        "I won't spoil a plot unless you reveal spoilers, and I won't hand you an adult-rated title unless you ask.";

    public static string Greeting(string seed) => Pick(
        seed,
        "Ooh-wee. I'm Mr. Poopybutthole, the night clerk. Mood, genre, or a title — I'll take it from there.",
        "Welcome in. I'm Mr. Poopybutthole. The returns bin can wait. What are we watching?");

    public static string Meme(MemeLine line) =>
        $"Ooh-wee. {MemeBank.Format(line)}";

    public static string UnknownMeme() =>
        "I don't know a line from that one I can stand behind, and I won't invent a quote.";

    public static string MemeFallback(string title, TriviaFact? fact, MemeLine? neighbor)
    {
        var sourced = fact is null ? "" : $" Here's one I can source: {fact.Text}";
        var note = $"I don't have a line from {title} I can stand behind, and I won't invent one.{sourced}";
        if (neighbor is null)
        {
            return note;
        }

        return $"{note} The shelf next to it does have a line. {MemeBank.Format(neighbor)}";
    }

    public static string Reveal(bool alreadyOn) => alreadyOn
        ? "Spoilers are on. Ask me about a title and I'll include the notes I had flagged."
        : "Spoilers stay covered until you turn on Reveal spoilers. I don't drop endings in the chat cold.";
}
