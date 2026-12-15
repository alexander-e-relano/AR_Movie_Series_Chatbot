using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Marquee.Domain.Catalog;

namespace Marquee.CatalogBuilder;

internal sealed partial class CatalogAssembler
{
    public List<TitleEntry> Build(
        IReadOnlyList<SeedTitle> seeds,
        IReadOnlyDictionary<string, WikiPage> pages,
        IReadOnlyDictionary<string, WdEntity> entities,
        IReadOnlyDictionary<string, string> labels,
        IReadOnlyDictionary<string, MazeShow?> shows,
        List<string> skipped)
    {
        var entries = new List<TitleEntry>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var seed in seeds)
        {
            if (!pages.TryGetValue(seed.WikipediaTitle, out var page) || page.Missing || string.IsNullOrWhiteSpace(page.Extract))
            {
                skipped.Add($"{seed.WikipediaTitle}: no Wikipedia lead.");
                continue;
            }

            entities.TryGetValue(page.Qid ?? "", out var entity);
            shows.TryGetValue(seed.WikipediaTitle, out var show);
            if (!TypeMatches(seed, entity, labels))
            {
                skipped.Add($"{seed.WikipediaTitle}: Wikidata type does not match {seed.Kind}.");
                continue;
            }

            var entry = TryBuild(seed, page, entity, labels, show, ids, out var reason);
            if (entry is null)
            {
                skipped.Add($"{seed.WikipediaTitle}: {reason}");
                continue;
            }

            var errors = CatalogValidator.ValidateEntry(entry, ids: null);
            if (errors.Count > 0)
            {
                skipped.Add($"{seed.WikipediaTitle}: {errors[0]}");
                continue;
            }

            entries.Add(entry);
        }

        return entries;
    }

    private static TitleEntry? TryBuild(
        SeedTitle seed,
        WikiPage page,
        WdEntity? entity,
        IReadOnlyDictionary<string, string> labels,
        MazeShow? show,
        ISet<string> ids,
        out string reason)
    {
        reason = "";
        var wikiUrl = string.IsNullOrWhiteSpace(page.Url)
            ? "https://en.wikipedia.org/wiki/" + page.Title.Replace(' ', '_')
            : page.Url;
        var sentences = SpoilerGuard.Sentences(page.Extract)
            .Select(sentence => sentence.Trim())
            .Where(sentence => sentence.Length > 0 && !sentence.Contains('<') && !sentence.Contains("may refer to", StringComparison.OrdinalIgnoreCase))
            .ToArray();
        var safe = sentences.Where(sentence => !SpoilerGuard.ContainsCue(sentence)).ToArray();
        var used = 0;
        var synopsis = "";
        var fromWikipedia = true;
        if (safe.Length >= 2)
        {
            synopsis = safe[0] + " " + safe[1];
            used = synopsis.Length <= 720 ? 2 : 1;
            if (synopsis.Length > 720)
            {
                synopsis = safe[0];
            }
        }
        else if (safe.Length == 1)
        {
            synopsis = safe[0];
            used = 1;
        }

        if (synopsis.Length < 40 && show?.Summary is not null)
        {
            var (mazeSafe, _) = SpoilerGuard.Partition(StripHtml(show.Summary));
            if (mazeSafe.Length >= 40 && !SpoilerGuard.ContainsCue(mazeSafe))
            {
                synopsis = mazeSafe.Length > 720 ? SpoilerGuard.Sentences(mazeSafe).FirstOrDefault() ?? mazeSafe : mazeSafe;
                fromWikipedia = false;
                used = 0;
            }
        }

        if (synopsis.Length < 40 || SpoilerGuard.ContainsCue(synopsis))
        {
            reason = "no spoiler-safe synopsis.";
            return null;
        }

        var year = ChooseYear(safe.FirstOrDefault() ?? synopsis, entity, show);
        if (year is null)
        {
            reason = "no year.";
            return null;
        }

        var genres = GenresOf(entity, show, labels);
        if (genres.Length == 0)
        {
            reason = "no mapped genres.";
            return null;
        }

        var people = PeopleOf(seed, entity, labels);
        if (people.Length == 0)
        {
            reason = "no people.";
            return null;
        }

        var runtime = entity?.RuntimeMinutes;
        var seasons = entity?.Seasons ?? show?.SeasonCount;
        if (seed.Kind == TitleKind.Series)
        {
            if (show?.Runtime is >= 5 and <= 180)
            {
                runtime = show.Runtime;
            }
            else if (runtime is < 5 or > 180)
            {
                runtime = null;
            }
        }
        else if (runtime is < 40 or > 300)
        {
            runtime = null;
        }

        if (runtime is null && seasons is null)
        {
            reason = "no runtime or season count.";
            return null;
        }

        var trivia = new List<TriviaFact>();
        foreach (var sentence in safe.Skip(used))
        {
            if (sentence.Length is < 40 or > 420 || !Factual().IsMatch(sentence))
            {
                continue;
            }

            trivia.Add(new TriviaFact
            {
                Text = sentence,
                SourceUrl = wikiUrl,
                SourceName = "Wikipedia",
                Spoiler = false
            });
            if (trivia.Count == 5)
            {
                break;
            }
        }

        if (trivia.Count < 2 && entity is not null && page.Qid is not null)
        {
            foreach (var fact in WikidataFacts(entity, labels, page.Qid, runtime, seasons))
            {
                if (trivia.Any(existing => existing.Text.Contains(fact.Text, StringComparison.OrdinalIgnoreCase) || fact.Text.Contains(existing.Text, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                trivia.Add(fact);
                if (trivia.Count == 5)
                {
                    break;
                }
            }
        }

        var spoiler = sentences.FirstOrDefault(sentence => SpoilerGuard.ContainsCue(sentence) && sentence.Length is >= 40 and <= 420);
        if (spoiler is not null && trivia.Count is >= 2 and <= 4)
        {
            trivia.Add(new TriviaFact
            {
                Text = spoiler,
                SourceUrl = wikiUrl,
                SourceName = "Wikipedia",
                Spoiler = true
            });
        }

        if (trivia.Count is < 2 or > 5)
        {
            reason = $"trivia count {trivia.Count}.";
            return null;
        }

        var display = DisplayTitles.Clean(seed.CommonName ?? seed.WikipediaTitle);
        var aliases = new List<string>();
        if (!display.Equals(page.Title, StringComparison.OrdinalIgnoreCase))
        {
            aliases.Add(page.Title);
        }

        if (seed.CommonName is not null && !seed.CommonName.Equals(display, StringComparison.OrdinalIgnoreCase))
        {
            aliases.Add(seed.CommonName);
        }

        return new TitleEntry
        {
            Id = UniqueId(display, year.Value, seed.Kind, ids),
            Title = display,
            Kind = seed.Kind,
            Year = year.Value,
            Genres = genres,
            RuntimeMinutes = runtime,
            SeasonCount = seed.Kind == TitleKind.Series ? seasons : null,
            ContentRating = RatingOf(seed.Kind, entity, labels),
            Synopsis = synopsis,
            People = people,
            PosterUrl = seed.Kind == TitleKind.Series ? show?.ImageUrl : null,
            Trivia = trivia.ToArray(),
            WikipediaUrl = wikiUrl,
            WikidataUrl = page.Qid is null ? null : "https://www.wikidata.org/wiki/" + page.Qid,
            TvmazeUrl = show?.Url,
            SynopsisFromWikipedia = fromWikipedia,
            Aliases = aliases.ToArray(),
            OriginalLanguages = LanguagesOf(seed, entity, labels, show),
            Notability = page.Length
        };
    }

    internal static bool TypeMatches(SeedTitle seed, WdEntity? entity, IReadOnlyDictionary<string, string> labels)
    {
        if (entity is null || entity.InstanceOf.Length == 0)
        {
            return true;
        }

        var names = entity.InstanceOf
            .Select(id => labels.TryGetValue(id, out var label) ? label : "")
            .Where(label => label.Length > 0)
            .ToArray();
        if (names.Length == 0)
        {
            return true;
        }

        var film = names.Any(IsFilmLabel);
        var series = names.Any(IsSeriesLabel);
        return seed.Kind == TitleKind.Movie ? film && !series : series && !film;
    }

    private static bool IsFilmLabel(string name)
    {
        var lower = name.ToLowerInvariant();
        return lower.Contains("film") || lower.Contains("movie");
    }

    private static bool IsSeriesLabel(string name)
    {
        var lower = name.ToLowerInvariant();
        if (lower.Contains("film") || lower.Contains("movie") || lower.Contains("manga") || lower.Contains("manhwa") || lower.Contains("novel") || lower.Contains("book"))
        {
            return false;
        }

        return lower.Contains("television") || lower.Contains("miniseries") || lower.Contains("web series") || lower.Contains("anime");
    }

    private static string[] LanguagesOf(SeedTitle seed, WdEntity? entity, IReadOnlyDictionary<string, string> labels, MazeShow? show)
    {
        if (seed.Kind == TitleKind.Series)
        {
            var name = Languages.Normalize(show?.Language);
            return name is null ? [] : [name];
        }

        if (entity is null)
        {
            return [];
        }

        return entity.Languages
            .Select(id => labels.TryGetValue(id, out var label) ? Languages.Normalize(label) : null)
            .Where(name => name is not null)
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static int? ChooseYear(string text, WdEntity? entity, MazeShow? show)
    {
        var match = YearInText().Match(text);
        if (match.Success && int.TryParse(match.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var fromText) && fromText is >= 1888 and <= 2026)
        {
            return fromText;
        }

        var listed = entity?.Years.Where(year => year is >= 1888 and <= 2026).ToArray() ?? [];
        if (listed.Length > 0)
        {
            return listed.Min();
        }

        return show?.Year is >= 1888 and <= 2026 ? show.Year : null;
    }

    private static string[] GenresOf(WdEntity? entity, MazeShow? show, IReadOnlyDictionary<string, string> labels)
    {
        var genres = new List<string>();
        void Add(string? label)
        {
            foreach (var genre in GenreMap.FromLabel(label))
            {
                if (!genres.Contains(genre))
                {
                    genres.Add(genre);
                }
            }
        }

        if (entity is not null)
        {
            foreach (var id in entity.Genres)
            {
                if (labels.TryGetValue(id, out var label))
                {
                    Add(label);
                }
            }
        }

        if (show is not null)
        {
            foreach (var label in show.Genres)
            {
                Add(label);
            }
        }

        return genres.Take(5).ToArray();
    }

    private static string[] PeopleOf(SeedTitle seed, WdEntity? entity, IReadOnlyDictionary<string, string> labels)
    {
        if (entity is null)
        {
            return [];
        }

        string[] Names(IEnumerable<string> ids, int take) =>
            ids.Select(id => labels.TryGetValue(id, out var name) ? name : null)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(take)
                .ToArray();

        var people = seed.Kind == TitleKind.Movie
            ? Names(entity.Directors, 3).Concat(Names(entity.Cast, 5)).Concat(Names(entity.Writers, 2))
            : Names(entity.Creators, 3).Concat(Names(entity.Cast, 5)).Concat(Names(entity.Directors, 2));
        return people.Distinct(StringComparer.OrdinalIgnoreCase).Take(8).ToArray();
    }

    private static string? RatingOf(TitleKind kind, WdEntity? entity, IReadOnlyDictionary<string, string> labels)
    {
        var names = entity is null
            ? []
            : entity.Ratings
                .Select(id => labels.TryGetValue(id, out var name) ? name : null)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Cast<string>()
                .ToArray();
        if (kind == TitleKind.Movie)
        {
            return names.Select(ContentRatings.FindIn).FirstOrDefault(rating => rating is "G" or "PG" or "PG-13" or "R" or "NC-17" or "NR") ?? "NR";
        }

        return names.Select(ContentRatings.FindIn).FirstOrDefault(ContentRatings.IsTelevision);
    }

    private static IEnumerable<TriviaFact> WikidataFacts(WdEntity entity, IReadOnlyDictionary<string, string> labels, string qid, int? runtime, int? seasons)
    {
        string[] Names(IEnumerable<string> ids, int take) =>
            ids.Select(id => labels.TryGetValue(id, out var name) ? name : null)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(take)
                .ToArray();

        TriviaFact Fact(string text, string property) => new()
        {
            Text = text,
            SourceUrl = $"https://www.wikidata.org/wiki/{qid}#{property}",
            SourceName = "Wikidata",
            Spoiler = false
        };

        var directors = Names(entity.Directors, 2);
        if (directors.Length > 0)
        {
            yield return Fact($"Directed by {JoinNames(directors)}.", "P57");
        }

        var creators = Names(entity.Creators, 2);
        if (creators.Length > 0)
        {
            yield return Fact($"Created by {JoinNames(creators)}.", "P170");
        }

        var writers = Names(entity.Writers, 2);
        if (writers.Length > 0)
        {
            yield return Fact($"Written by {JoinNames(writers)}.", "P58");
        }

        var composers = Names(entity.Composers, 1);
        if (composers.Length == 1)
        {
            yield return Fact($"Music by {composers[0]}.", "P86");
        }

        var basedOn = Names(entity.BasedOn, 1);
        if (basedOn.Length == 1)
        {
            yield return Fact($"Based on {basedOn[0]}.", "P144");
        }

        var networks = Names(entity.Networks, 1);
        if (networks.Length == 1)
        {
            yield return Fact($"Original network: {networks[0]}.", "P449");
        }

        if (seasons is int seasonCount)
        {
            yield return Fact($"Wikidata lists {seasonCount} seasons.", "P2437");
        }

        if (runtime is int minutes)
        {
            yield return Fact($"The listed running time is {minutes} minutes.", "P2047");
        }

        var awards = Names(entity.Awards, 8).Where(name => AwardName().IsMatch(name)).Take(1).ToArray();
        if (awards.Length == 1)
        {
            yield return Fact($"Award received: {awards[0]}.", "P166");
        }

        if (entity.BoxOfficeUsd is long dollars && dollars > 0)
        {
            yield return Fact($"The box office figure listed on Wikidata is ${dollars.ToString("N0", CultureInfo.InvariantCulture)}.", "P2142");
        }

        var location = Names(entity.Locations, 1);
        if (location.Length == 1)
        {
            yield return Fact($"Filming location: {location[0]}.", "P915");
        }
    }

    private static string JoinNames(IReadOnlyList<string> names) => names.Count switch
    {
        0 => "",
        1 => names[0],
        2 => $"{names[0]} and {names[1]}",
        _ => string.Join(", ", names.Take(names.Count - 1)) + ", and " + names[^1]
    };

    private static string UniqueId(string title, int year, TitleKind kind, ISet<string> ids)
    {
        var slug = Slug(title);
        if (ids.Add(slug))
        {
            return slug;
        }

        slug = Slug($"{title}-{year}");
        if (ids.Add(slug))
        {
            return slug;
        }

        slug = $"{slug}-{(kind == TitleKind.Movie ? "film" : "series")}";
        ids.Add(slug);
        return slug;
    }

    private static string Slug(string title)
    {
        var builder = new StringBuilder(title.Length);
        foreach (var character in title.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(character);
            }
        }

        return SlugChars().Replace(builder.ToString().ToLowerInvariant(), "-").Trim('-');
    }

    private static string StripHtml(string html)
    {
        var text = Tags().Replace(html, " ");
        return System.Net.WebUtility.HtmlDecode(text);
    }

    [GeneratedRegex(@"\b(directed|written|starred|stars|starring|produced|award|oscar|emmy|golden globe|nominated|grossed|box office|filmed|based on|adapted|composed|broadcast|premiered|created|won|budget|registry|season|released|debuted|spin-off|developed|academy|bafta|million|billion)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Factual();

    [GeneratedRegex(@"\b(18|19|20)\d{2}\b")]
    private static partial Regex YearInText();

    [GeneratedRegex(@"\b(G|PG-13|PG|R|NC-17|TV-MA|TV-14|TV-PG|TV-G|TV-Y7|TV-Y|X)\b|FSK|BBFC", RegexOptions.IgnoreCase)]
    private static partial Regex UsefulRating();

    [GeneratedRegex(@"^(G|PG|PG-13|R|NC-17|TV-MA|TV-14|TV-PG|TV-G|TV-Y7|TV-Y|X)$", RegexOptions.IgnoreCase)]
    private static partial Regex ExactRating();

    [GeneratedRegex(@"Academy Award|Emmy|Golden Globe|BAFTA|National Film Registry", RegexOptions.IgnoreCase)]
    private static partial Regex AwardName();

    [GeneratedRegex(@"[^a-z0-9]+")]
    private static partial Regex SlugChars();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex Tags();
}
