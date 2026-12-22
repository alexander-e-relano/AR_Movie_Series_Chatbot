using System.Text.RegularExpressions;
using Marquee.Domain.Catalog;
using Marquee.Domain.Recommend;

namespace Marquee.Domain.Chat;

public sealed partial class RulesChatBrain(ITitleCatalog catalog, IRecommendationEngine engine, IntentParser parser) : IChatBrain
{
    public ChatReply Reply(ChatRequest request)
    {
        var intent = parser.Parse(request.Message);
        intent = AttachShelfLanguage(intent, request.Message);
        var includeAdult = request.IncludeAdult || intent.IncludeAdult;
        intent = intent with { IncludeAdult = includeAdult };
        return intent.Kind switch
        {
            IntentKind.Help => Text(IntentKind.Help, ReplyTemplates.Help()),
            IntentKind.Greeting => Text(IntentKind.Greeting, ReplyTemplates.Greeting(request.Message)),
            IntentKind.OffTopic => new ChatReply
            {
                Intent = IntentKind.OffTopic,
                IsRedirect = true,
                Text = ReplyTemplates.Redirect(request.Message)
            },
            IntentKind.RevealSpoilers => Text(IntentKind.RevealSpoilers, ReplyTemplates.Reveal(request.SpoilersRevealed)),
            IntentKind.WatchlistPick => PickWatchlist(request),
            IntentKind.RandomFact => RandomFact(request),
            IntentKind.Meme => Meme(request, intent),
            IntentKind.MoreLike => MoreLike(request, intent),
            IntentKind.AboutTitle => About(request, intent),
            IntentKind.Trivia => Trivia(request, intent),
            IntentKind.Recommend or IntentKind.More => Recommend(request, intent),
            _ => Text(IntentKind.Help, ReplyTemplates.Help())
        };
    }

    private ChatReply PickWatchlist(ChatRequest request)
    {
        var saved = request.WatchlistIds
            .Select(catalog.FindById)
            .Where(entry => entry is not null)
            .Cast<TitleEntry>()
            .ToArray();
        if (saved.Length == 0)
        {
            return new ChatReply
            {
                Intent = IntentKind.WatchlistPick,
                KnowsAnswer = false,
                Text = "Your watchlist is empty. Save a title from Discover and ask me again."
            };
        }

        var pick = saved[(request.Random ?? Random.Shared).Next(saved.Length)];
        var facts = VisibleFacts(pick, request.SpoilersRevealed).Take(2).ToArray();
        return new ChatReply
        {
            Intent = IntentKind.WatchlistPick,
            KnowsAnswer = true,
            Text = $"From your watchlist, I'd hand you {pick.Title} ({pick.Year}).",
            Titles = [pick],
            Facts = facts
        };
    }

    private ChatReply Recommend(ChatRequest request, ParsedIntent intent)
    {
        var query = ToQuery(intent, request.ShownTitleIds);
        var result = engine.Recommend(query, 4);
        if (result.Titles.Count == 0)
        {
            return new ChatReply
            {
                Intent = intent.Kind,
                KnowsAnswer = false,
                AdultTitlesHidden = result.AdultTitlesHidden,
                Text = result.AdultTitlesHidden
                    ? "I don't know a match I can hand you without going into the adult aisle. Ask for something R-rated or TV-MA if that's what you want."
                    : ReplyTemplates.NoMatch(request.Message)
            };
        }

        var text = ReplyTemplates.Recommend(request.Message, intent.Mood, result.AdultTitlesHidden);
        if (StableSlot(request.Message) == 0)
        {
            text += " " + MemeBank.Format(MemeBank.Pick(request.Random ?? Random.Shared, intent.IncludeAdult));
        }

        return new ChatReply
        {
            Intent = intent.Kind,
            Text = text,
            Titles = result.Titles.ToArray(),
            AdultTitlesHidden = result.AdultTitlesHidden
        };
    }

    private ChatReply Meme(ChatRequest request, ParsedIntent intent)
    {
        if (!string.IsNullOrWhiteSpace(intent.TitleQuery))
        {
            var known = catalog.FindBestTitle(intent.TitleQuery);
            var line = MemeBank.ForWork(intent.TitleQuery);
            line ??= known is null ? null : MemeBank.LinesFor(known.Title, known.Aliases).FirstOrDefault();
            if (line is not null)
            {
                return Quote(line);
            }

            if (known is not null)
            {
                return MemeFallback(request, known, intent.IncludeAdult);
            }

            return new ChatReply
            {
                Intent = IntentKind.Meme,
                KnowsAnswer = true,
                Text = ReplyTemplates.UnknownMeme()
            };
        }

        var picked = MemeBank.Pick(request.Random ?? Random.Shared, intent.IncludeAdult);
        return Quote(picked);
    }

    private ChatReply MemeFallback(ChatRequest request, TitleEntry known, bool includeAdult)
    {
        var fact = VisibleFacts(known, request.SpoilersRevealed).FirstOrDefault();
        var neighbor = engine.MoreLike(known, new RecommendationQuery { IncludeAdult = includeAdult }, 6)
            .Select(title => (title, line: MemeBank.LinesFor(title.Title, title.Aliases).FirstOrDefault(candidate => !candidate.Adult || includeAdult)))
            .FirstOrDefault(pair => pair.line is not null);
        if (fact is null && neighbor.line is null)
        {
            return new ChatReply
            {
                Intent = IntentKind.Meme,
                KnowsAnswer = true,
                Text = ReplyTemplates.UnknownMeme(),
                Titles = [known]
            };
        }

        return new ChatReply
        {
            Intent = IntentKind.Meme,
            KnowsAnswer = true,
            Text = ReplyTemplates.MemeFallback(known.Title, fact, neighbor.line),
            Titles = neighbor.title is null ? [known] : [known, neighbor.title],
            Facts = fact is null ? [] : [fact],
            MemeMediaId = neighbor.line?.MediaId,
            MemeProvider = neighbor.line?.Provider,
            MemeAttribution = neighbor.line?.Attribution,
            MemeAlt = neighbor.line is null ? null : $"{neighbor.line.Quote} — {neighbor.line.Work}"
        };
    }

    private static ChatReply Quote(MemeLine line) => new()
    {
        Intent = IntentKind.Meme,
        Text = ReplyTemplates.Meme(line),
        MemeMediaId = line.MediaId,
        MemeProvider = line.Provider,
        MemeAttribution = line.Attribution,
        MemeAlt = $"{line.Quote} — {line.Work}"
    };

    private static int StableSlot(string seed)
    {
        var hash = 23;
        foreach (var character in seed)
        {
            hash = unchecked(hash * 31 + character);
        }

        return (hash & 0x7fffffff) % 4;
    }

    private ChatReply MoreLike(ChatRequest request, ParsedIntent intent)
    {
        var seed = catalog.FindBestTitle(intent.TitleQuery ?? "");
        if (seed is null)
        {
            return Unknown(intent.Kind, intent.TitleQuery, request.Message);
        }

        var includeAdult = intent.IncludeAdult || ContentRatings.IsAdult(seed.ContentRating);
        var matches = engine.MoreLike(seed, ToQuery(intent, request.ShownTitleIds) with { IncludeAdult = includeAdult }, 4);
        return new ChatReply
        {
            Intent = IntentKind.MoreLike,
            Text = matches.Count == 0
                ? $"I know {seed.Title}, and I don't know a close neighbor that fits the rest of that."
                : ReplyTemplates.MoreLike(request.Message, seed.Title),
            Titles = matches.ToArray(),
            KnowsAnswer = true
        };
    }

    private ChatReply About(ChatRequest request, ParsedIntent intent)
    {
        var title = catalog.FindBestTitle(intent.TitleQuery ?? "");
        if (title is null)
        {
            return Unknown(IntentKind.AboutTitle, intent.TitleQuery, request.Message);
        }

        var (synopsis, _) = SpoilerGuard.Partition(title.Synopsis);
        if (string.IsNullOrWhiteSpace(synopsis))
        {
            synopsis = "I have this one, but the summary on the card isn't safe to read out loud.";
        }

        return new ChatReply
        {
            Intent = IntentKind.AboutTitle,
            Text = ReplyTemplates.About(request.Message, title, synopsis),
            Titles = [title],
            Facts = VisibleFacts(title, request.SpoilersRevealed).Take(2).ToArray()
        };
    }

    private ChatReply Trivia(ChatRequest request, ParsedIntent intent)
    {
        var title = catalog.FindBestTitle(intent.TitleQuery ?? "");
        if (title is null)
        {
            return Unknown(IntentKind.Trivia, intent.TitleQuery, request.Message);
        }

        var facts = VisibleFacts(title, request.SpoilersRevealed).ToArray();
        var text = facts.Length == 0
            ? $"I don't know a spoiler-safe fact for {title.Title}. Turn on Reveal spoilers if you want the flagged notes, and I still won't invent one."
            : ReplyTemplates.TriviaIntro(request.Message, title.Title);
        return new ChatReply
        {
            Intent = IntentKind.Trivia,
            Text = text,
            Titles = [title],
            Facts = facts,
            KnowsAnswer = facts.Length > 0 || request.SpoilersRevealed
        };
    }

    private ChatReply RandomFact(ChatRequest request)
    {
        var pick = catalog.RandomAttributedFact(request.Random ?? Random.Shared, request.SpoilersRevealed);
        if (pick is null)
        {
            return new ChatReply
            {
                Intent = IntentKind.RandomFact,
                KnowsAnswer = false,
                Text = "I don't know a fact I can stand behind right now."
            };
        }

        return new ChatReply
        {
            Intent = IntentKind.RandomFact,
            Text = ReplyTemplates.RandomIntro(request.Message),
            Facts = [pick.Value.Fact],
            FactTitle = pick.Value.Entry.Title,
            FactTitleId = pick.Value.Entry.Id
        };
    }

    private static ChatReply Unknown(IntentKind kind, string? title, string seed) => new()
    {
        Intent = kind,
        KnowsAnswer = false,
        UnresolvedTitle = title,
        Text = ReplyTemplates.UnknownTitle(seed)
    };

    private static IEnumerable<TriviaFact> VisibleFacts(TitleEntry title, bool spoilers) =>
        title.Trivia.Where(fact => spoilers || !fact.Spoiler);

    private ParsedIntent AttachShelfLanguage(ParsedIntent intent, string message)
    {
        if (intent.Language is not null)
        {
            return intent;
        }

        var shelfNames = catalog.All.SelectMany(Languages.Of).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var language = intent.Language ?? Languages.Mention(message, shelfNames);
        if (language is null)
        {
            return intent;
        }

        var next = intent.Language is null ? intent with { Language = language } : intent;
        if (next.Kind is IntentKind.Recommend or IntentKind.More or IntentKind.MoreLike)
        {
            return next;
        }

        var stripped = KindWords().Replace(Languages.Strip(message, shelfNames), " ");
        stripped = Space().Replace(stripped, " ").Trim();
        return stripped.Length < 2 && next.Kind is IntentKind.AboutTitle or IntentKind.Help
            ? next with { Kind = IntentKind.Recommend, TitleQuery = null }
            : next;
    }

    [GeneratedRegex(@"\b(movies|movie|films|film|shows|show|series|tv|television)\b", RegexOptions.IgnoreCase)]
    private static partial Regex KindWords();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Space();

    private static RecommendationQuery ToQuery(ParsedIntent intent, IReadOnlyList<string> exclude) => new()
    {
        Kind = intent.Type,
        Mood = intent.Mood,
        Genres = intent.Genres,
        Year = intent.Year,
        DecadeStart = intent.DecadeStart,
        Runtime = intent.Runtime,
        Rating = intent.Rating,
        Language = intent.Language,
        IncludeAdult = intent.IncludeAdult,
        ExcludeIds = exclude
    };

    private static ChatReply Text(IntentKind kind, string text) => new()
    {
        Intent = kind,
        Text = text
    };
}
