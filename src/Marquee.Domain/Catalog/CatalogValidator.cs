using System.Text.RegularExpressions;

namespace Marquee.Domain.Catalog;

public static partial class CatalogValidator
{
    public const int MinimumEntries = 300;

    public static IReadOnlyList<string> Validate(CatalogDocument? document)
    {
        var errors = new List<string>();
        if (document is null)
        {
            return ["Catalog document is missing."];
        }

        if (document.Entries.Length < MinimumEntries)
        {
            errors.Add($"Catalog has {document.Entries.Length} entries; {MinimumEntries} are required.");
        }

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in document.Entries)
        {
            errors.AddRange(ValidateEntry(entry, ids));
        }

        return errors;
    }

    public static IReadOnlyList<string> ValidateEntry(TitleEntry entry, ISet<string>? ids = null)
    {
        var errors = new List<string>();
        var label = string.IsNullOrWhiteSpace(entry.Title) ? "(untitled)" : entry.Title;

        if (string.IsNullOrWhiteSpace(entry.Id) || !Slug().IsMatch(entry.Id))
        {
            errors.Add($"{label}: id is missing or not a lowercase slug.");
        }
        else if (ids is not null && !ids.Add(entry.Id))
        {
            errors.Add($"{label}: duplicate id '{entry.Id}'.");
        }

        if (string.IsNullOrWhiteSpace(entry.Title))
        {
            errors.Add($"{entry.Id}: title is required.");
        }

        if (entry.Year is < 1888 or > 2026)
        {
            errors.Add($"{label}: year {entry.Year} is outside 1888–2026.");
        }

        if (entry.Genres is null || entry.Genres.Length == 0 || entry.Genres.Any(string.IsNullOrWhiteSpace))
        {
            errors.Add($"{label}: at least one genre is required.");
        }

        if (string.IsNullOrWhiteSpace(entry.Synopsis) || entry.Synopsis.Trim().Length < 40)
        {
            errors.Add($"{label}: synopsis is missing or too short.");
        }
        else if (SpoilerGuard.ContainsCue(entry.Synopsis))
        {
            errors.Add($"{label}: synopsis contains a spoiler cue.");
        }

        if (entry.People is null || entry.People.Length == 0 || entry.People.Any(string.IsNullOrWhiteSpace))
        {
            errors.Add($"{label}: at least one person is required.");
        }

        if (entry.RuntimeMinutes is null && entry.SeasonCount is null)
        {
            errors.Add($"{label}: runtime or season count is required.");
        }

        if (entry.OriginalLanguages is not null)
        {
            foreach (var language in entry.OriginalLanguages)
            {
                if (!string.Equals(Languages.Normalize(language), language, StringComparison.Ordinal))
                {
                    errors.Add($"{label}: language '{language}' is not a sourced language name.");
                }
            }
        }

        if (entry.Kind == TitleKind.Movie && !ContentRatings.IsMpaOrNr(entry.ContentRating))
        {
            errors.Add($"{label}: movies need an MPA rating or NR.");
        }

        if (entry.Kind == TitleKind.Series && !string.IsNullOrWhiteSpace(entry.ContentRating) && !ContentRatings.IsTelevision(entry.ContentRating))
        {
            errors.Add($"{label}: series ratings must be a TV Parental Guideline.");
        }

        if (entry.Kind == TitleKind.Movie && !string.IsNullOrWhiteSpace(entry.PosterUrl))
        {
            errors.Add($"{label}: movies must use the generated poster, not an image URL.");
        }

        if (entry.Kind == TitleKind.Series
            && !string.IsNullOrWhiteSpace(entry.PosterUrl)
            && !entry.PosterUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
            && !HostIsTvmaze(entry.PosterUrl))
        {
            errors.Add($"{label}: series poster must be an https TVmaze URL.");
        }

        if (entry.Kind == TitleKind.Series && !string.IsNullOrWhiteSpace(entry.PosterUrl) && !HostIsTvmaze(entry.PosterUrl))
        {
            errors.Add($"{label}: series poster host must be tvmaze.com.");
        }

        if (string.IsNullOrWhiteSpace(entry.WikipediaUrl) || !IsHttp(entry.WikipediaUrl))
        {
            errors.Add($"{label}: Wikipedia URL is required.");
        }

        if (entry.Trivia is null || entry.Trivia.Length is < 2 or > 5)
        {
            errors.Add($"{label}: 2 to 5 trivia facts are required.");
        }
        else
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var fact in entry.Trivia)
            {
                if (string.IsNullOrWhiteSpace(fact.Text))
                {
                    errors.Add($"{label}: trivia text is empty.");
                }
                else if (!seen.Add(fact.Text))
                {
                    errors.Add($"{label}: duplicate trivia text.");
                }

                if (!IsHttp(fact.SourceUrl) || !IsAllowedSource(fact.SourceUrl))
                {
                    errors.Add($"{label}: trivia is missing a Wikipedia or Wikidata source URL.");
                }

                if (string.IsNullOrWhiteSpace(fact.SourceName))
                {
                    errors.Add($"{label}: trivia source name is required.");
                }
            }
        }

        return errors;
    }

    private static bool HostIsTvmaze(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Host.EndsWith("tvmaze.com", StringComparison.OrdinalIgnoreCase);

    private static bool IsHttp(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);

    private static bool IsAllowedSource(string url) =>
        url.Contains("wikipedia.org", StringComparison.OrdinalIgnoreCase)
        || url.Contains("wikidata.org", StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex Slug();
}
