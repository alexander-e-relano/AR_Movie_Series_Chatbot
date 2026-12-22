using System.Globalization;
using System.Text.RegularExpressions;
using Marquee.Domain.Catalog;

namespace Marquee.Domain.Chat;

public sealed partial class IntentParser
{
    public ParsedIntent Parse(string? message)
    {
        var text = Normalize(message);
        if (WatchlistPattern().IsMatch(text))
        {
            return new ParsedIntent { Kind = IntentKind.WatchlistPick };
        }

        if (text.Length == 0 || HelpPattern().IsMatch(text))
        {
            return new ParsedIntent { Kind = IntentKind.Help };
        }

        if (GreetingPattern().IsMatch(text))
        {
            return new ParsedIntent { Kind = IntentKind.Greeting };
        }

        if (RandomPattern().IsMatch(text))
        {
            return new ParsedIntent { Kind = IntentKind.RandomFact };
        }

        if (RevealPattern().IsMatch(text))
        {
            return new ParsedIntent { Kind = IntentKind.RevealSpoilers };
        }

        if (MemeExactPattern().IsMatch(text))
        {
            return new ParsedIntent { Kind = IntentKind.Meme };
        }

        var memeAbout = MemeAboutPattern().Match(text);
        if (memeAbout.Success)
        {
            var title = CleanTitle(memeAbout.Groups[1].Value);
            if (!IsWeakTitle(title))
            {
                return new ParsedIntent { Kind = IntentKind.Meme, TitleQuery = title };
            }
        }

        if (IsOffTopic(text))
        {
            return new ParsedIntent { Kind = IntentKind.OffTopic };
        }

        var moreLike = MoreLikePattern().Match(text);
        if (moreLike.Success)
        {
            var title = CleanTitle(moreLike.Groups[1].Value);
            if (!IsWeakTitle(title))
            {
                return Build(IntentKind.MoreLike, text, title);
            }
        }

        var trivia = TriviaPattern().Match(text);
        if (trivia.Success)
        {
            var title = CleanTitle(trivia.Groups[1].Value);
            if (!IsWeakTitle(title))
            {
                return Build(IntentKind.Trivia, text, title);
            }
        }

        var about = AboutPattern().Match(text);
        if (about.Success)
        {
            var title = CleanTitle(about.Groups[1].Value);
            if (!IsWeakTitle(title) && !IsOffTopic(title))
            {
                return Build(IntentKind.AboutTitle, text, title);
            }
        }

        if (MorePattern().IsMatch(text))
        {
            return Build(IntentKind.More, text, null);
        }

        var draft = Build(IntentKind.Recommend, text, null);
        if (IsRecommend(text) || draft.Runtime is not null || draft.Year is not null || draft.DecadeStart is not null)
        {
            return draft;
        }

        if ((draft.Mood is not null || draft.Genres.Length > 0 || draft.Type is not null || draft.Language is not null) && Leftover(text).Length < 2)
        {
            return draft;
        }

        if (QuestionPattern().IsMatch(text))
        {
            return new ParsedIntent { Kind = IntentKind.OffTopic };
        }

        var bare = CleanTitle(text);
        return IsWeakTitle(bare)
            ? new ParsedIntent { Kind = IntentKind.Help }
            : new ParsedIntent { Kind = IntentKind.AboutTitle, TitleQuery = bare };
    }

    private static ParsedIntent Build(IntentKind kind, string text, string? title)
    {
        var slots = string.IsNullOrWhiteSpace(title)
            ? text
            : TitleMention().Replace(text, " ");
        if (!string.IsNullOrWhiteSpace(title))
        {
            slots = Regex.Replace(slots, Regex.Escape(title), " ", RegexOptions.IgnoreCase);
        }

        return new ParsedIntent
        {
            Kind = kind,
            TitleQuery = title,
            Mood = MoodMap.FindIn(slots),
            Genres = GenreMap.FindInText(slots).ToArray(),
            Type = DetectKind(text),
            Year = FindYear(slots),
            DecadeStart = FindDecade(slots),
            Runtime = FindRuntime(slots),
            Rating = ContentRatings.FindIn(text),
            Language = Languages.Mention(slots),
            IncludeAdult = AdultPattern().IsMatch(text) || ContentRatings.IsAdult(ContentRatings.FindIn(text))
        };
    }

    private static string Leftover(string text)
    {
        var stripped = Languages.Strip(text);
        foreach (var mood in MoodMap.All)
        {
            foreach (var phrase in mood.Phrases)
            {
                stripped = Regex.Replace(stripped, $@"\b{Regex.Escape(phrase)}\b", " ", RegexOptions.IgnoreCase);
            }
        }

        foreach (var genre in GenrePhrases())
        {
            stripped = Regex.Replace(stripped, $@"\b{Regex.Escape(genre)}\b", " ", RegexOptions.IgnoreCase);
        }

        stripped = SlotWords().Replace(stripped, " ");
        stripped = RatingWords().Replace(stripped, " ");
        stripped = DecadeWords().Replace(stripped, " ");
        stripped = YearWords().Replace(stripped, " ");
        return Space().Replace(stripped, " ").Trim();
    }

    private static IEnumerable<string> GenrePhrases() =>
    [
        "science fiction", "sci-fi", "sci fi", "romantic comedy", "rom-com", "romcom", "true crime",
        "documentary", "animation", "animated", "anime", "horror", "thriller", "mystery", "romance",
        "romantic", "comedy", "drama", "crime", "action", "adventure", "family", "fantasy", "western",
        "history", "war", "sport", "sports", "musical", "biography", "sitcom"
    ];

    private static bool IsOffTopic(string text)
    {
        if (!OffTopicPattern().IsMatch(text) && !OffTopicPhrase().IsMatch(text))
        {
            return false;
        }

        return !MediaCue().IsMatch(text)
            && MoodMap.FindIn(text) is null
            && GenreMap.FindInText(text).Count == 0;
    }

    private static bool IsWeakTitle(string title)
    {
        var key = TitleSearch.Key(title);
        if (key.Length < 2)
        {
            return true;
        }

        return MoodMap.FindIn(key) is not null && Leftover(key).Length < 2
            || GenreMap.FindInText(key).Count > 0 && Leftover(key).Length < 2;
    }

    private static bool IsRecommend(string text) => RecommendPattern().IsMatch(text);

    private static TitleKind? DetectKind(string text)
    {
        var withoutShowMe = ShowMe().Replace(text, " ");
        var series = SeriesPattern().IsMatch(withoutShowMe);
        var movie = MoviePattern().IsMatch(withoutShowMe);
        if (series == movie)
        {
            return null;
        }

        return movie ? TitleKind.Movie : TitleKind.Series;
    }

    private static int? FindYear(string text)
    {
        var match = YearPattern().Match(text);
        if (!match.Success || !int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var year))
        {
            return null;
        }

        return year is >= 1888 and <= 2026 ? year : null;
    }

    private static int? FindDecade(string text)
    {
        var full = FullDecadePattern().Match(text);
        if (full.Success && int.TryParse(full.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var decade))
        {
            return decade;
        }

        var shortForm = ShortDecadePattern().Match(text);
        if (!shortForm.Success || !int.TryParse(shortForm.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var two))
        {
            return null;
        }

        return two switch
        {
            0 => 2000,
            10 => 2010,
            20 => 2020,
            _ => 1900 + two
        };
    }

    private static RuntimeBand? FindRuntime(string text)
    {
        if (ShortRuntimePattern().IsMatch(text))
        {
            return RuntimeBand.Short;
        }

        if (LongRuntimePattern().IsMatch(text))
        {
            return RuntimeBand.Long;
        }

        return null;
    }

    private static string CleanTitle(string value)
    {
        var text = value.Trim().Trim('"', '\'', '“', '”');
        text = Polite().Replace(text, " ");
        text = TitleQuery.Peel(text);
        text = LeadingKind().Replace(text, "");
        text = TrailingKind().Replace(text, "");
        text = TitleQuery.Peel(text);
        text = TrailingConstraint().Replace(text, "");
        return Space().Replace(text, " ").Trim();
    }

    private static string Normalize(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return "";
        }

        var text = message.Trim().ToLowerInvariant()
            .Replace('’', '\'')
            .Replace('“', '"')
            .Replace('”', '"');
        text = Punctuation().Replace(text, " ");
        return Space().Replace(text, " ").Trim();
    }

    [GeneratedRegex(@"^(pick from my watchlist|pick from watchlist|choose from my watchlist|what should i watch from my watchlist)$")]
    private static partial Regex WatchlistPattern();

    [GeneratedRegex(@"^(help|what can you do|how does this work|how do you work|commands|what do you know|who are you)$")]
    private static partial Regex HelpPattern();

    [GeneratedRegex(@"^(hi|hey|hello|howdy|yo|hiya|good morning|good evening|good afternoon|ooh-wee|ooh wee)$")]
    private static partial Regex GreetingPattern();

    [GeneratedRegex(@"^(meme me|drop a meme|hit me with a meme|give me a meme|quote me|iconic line)$")]
    private static partial Regex MemeExactPattern();

    [GeneratedRegex(@"^(?:(?:please|drop|give me|hit me with|gimme)\s+)?(?:a\s+)?(?:meme|iconic line|quote)\s+(?:about|from|for)\s+(.+)$")]
    private static partial Regex MemeAboutPattern();

    [GeneratedRegex(@"^(random fact|a random fact|fun fact|a fun fact|did you know|tell me a fact|surprise me|surprise fact)$")]
    private static partial Regex RandomPattern();

    [GeneratedRegex(@"\b(reveal spoilers?|show spoilers?|spoilers on|spoil it|with spoilers)\b")]
    private static partial Regex RevealPattern();

    [GeneratedRegex(@"\b(weather|forecast|temperature|celsius|fahrenheit|recipe|ingredients|homework|calculus|algebra|bitcoin|cryptocurrency|election|diagnose|symptom|dosage|cookbook|python|javascript)\b")]
    private static partial Regex OffTopicPattern();

    [GeneratedRegex(@"\b(stock price|write a function|python code|president of|prime minister|workout plan|diet plan|capital of|translate this|what time is it|football score|who won the game|super bowl|how do i cook|how do i bake)\b")]
    private static partial Regex OffTopicPhrase();

    [GeneratedRegex(@"\b(movie|movies|film|films|cinema|series|tv|television|sitcom|anime|documentary|episode|oscar|emmy|actor|actress|director|watch)\b")]
    private static partial Regex MediaCue();

    [GeneratedRegex(@"(?:more like|similar to|something like|movies like|films like|shows like|series like)\s+(.+)$")]
    private static partial Regex MoreLikePattern();

    [GeneratedRegex(@"(?:trivia|facts|a fact|fun facts|any facts)\s+(?:about|on|for)\s+(.+)$")]
    private static partial Regex TriviaPattern();

    [GeneratedRegex(@"^(?:please\s+)?(?:tell me about|what is|what's|whats|who is|who was|who directed|who stars in|who is in|do you know|do you have|have you got|have you heard of|have you seen|describe|info on|information about|details on|what about|should i watch|how do i watch|thoughts on|about)\s+(.+)$")]
    private static partial Regex AboutPattern();

    [GeneratedRegex(@"^(more|another|another one|more options|something else|what else|keep going|tell me more|go on)$")]
    private static partial Regex MorePattern();

    [GeneratedRegex(@"\b(recommend|suggest|suggestion|should i watch|to watch|give me|find me|i want|i feel like|in the mood|pick a|pick me|something|anything|what to watch|watch next)\b")]
    private static partial Regex RecommendPattern();

    [GeneratedRegex(@"^(how|what|why|when|who|where|can you|could you)\b")]
    private static partial Regex QuestionPattern();

    [GeneratedRegex(@"\bshow me\b")]
    private static partial Regex ShowMe();

    [GeneratedRegex(@"\b(tv|television|sitcom|anime|miniseries|docuseries|series|shows|show)\b")]
    private static partial Regex SeriesPattern();

    [GeneratedRegex(@"\b(movies|movie|films|film)\b")]
    private static partial Regex MoviePattern();

    [GeneratedRegex(@"\b(1[89]\d{2}|20[0-2]\d)\b(?!s)")]
    private static partial Regex YearPattern();

    [GeneratedRegex(@"\b((?:18|19|20)\d0)s\b")]
    private static partial Regex FullDecadePattern();

    [GeneratedRegex(@"\b(\d0)s\b")]
    private static partial Regex ShortDecadePattern();

    [GeneratedRegex(@"\b(short|shorter|quick|brief|under 90|under an hour|90 minutes|bite sized|bite-sized)\b")]
    private static partial Regex ShortRuntimePattern();

    [GeneratedRegex(@"\b(something long|a long|long movie|long film|over 2 hours|over 3 hours|three hours|two and a half hours|lengthy)\b")]
    private static partial Regex LongRuntimePattern();

    [GeneratedRegex(@"\b(r-rated|rated r|nc-17|tv-ma|tvma|x-rated|grown-up|grown up|adult)\b")]
    private static partial Regex AdultPattern();

    [GeneratedRegex(@"\b(please|thanks|thank you)\b")]
    private static partial Regex Polite();

    [GeneratedRegex(@"^(?:the\s+)?(?:movie|film|show|series|tv show)\s+")]
    private static partial Regex LeadingKind();

    [GeneratedRegex(@"\s+(?:tv series|tv show|series|show|movie|film)$")]
    private static partial Regex TrailingKind();

    [GeneratedRegex(@"\b(unrated|not rated|nr|nc-17|pg-13|pg|tv-ma|tv-14|tv-pg|tv-y7|tv-g|tv-y|r-rated|rated|g|r)\b", RegexOptions.IgnoreCase)]
    private static partial Regex RatingWords();

    [GeneratedRegex(@"\s+\b(?:but|from the|in the|set in|that's|that is|which is)\b.*$")]
    private static partial Regex TrailingConstraint();

    [GeneratedRegex(@"\b(more like|similar to|something like|movies like|films like|shows like|series like)\b")]
    private static partial Regex TitleMention();

    [GeneratedRegex(@"\b(a|an|the|something|anything|please|me|some|for|to|watch|i|want|give|find|recommend|suggest|movie|movies|film|films|show|shows|series|tv|television|from|in|of|and|or|but|with|rated|night|one|good|great|best|make|laugh)\b")]
    private static partial Regex SlotWords();

    [GeneratedRegex(@"\b(?:\d0s|(?:18|19|20)\d0s)\b")]
    private static partial Regex DecadeWords();

    [GeneratedRegex(@"\b(?:1[89]\d{2}|20[0-2]\d)\b")]
    private static partial Regex YearWords();

    [GeneratedRegex(@"[!?.,:;]+")]
    private static partial Regex Punctuation();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();
}
