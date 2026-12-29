namespace Marquee.Domain.Catalog;

public static class CatalogMerge
{
    public static CatalogDocument Merge(CatalogDocument existing, IReadOnlyList<TitleEntry> incoming)
    {
        var kept = existing.Entries.ToList();
        foreach (var entry in incoming)
        {
            var index = kept.FindIndex(current => SameTitle(current, entry));
            if (index < 0)
            {
                if (kept.Any(current => string.Equals(current.Id, entry.Id, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                kept.Add(entry);
                continue;
            }

            var current = kept[index];
            var rating = PreserveRating(current, entry);
            var languages = entry.OriginalLanguages is { Length: > 0 }
                ? entry.OriginalLanguages
                : current.OriginalLanguages ?? [];
            var languageChanged = !(current.OriginalLanguages ?? []).SequenceEqual(languages, StringComparer.Ordinal);
            var refreshed = entry with
            {
                Id = current.Id,
                ContentRating = rating,
                OriginalLanguages = languages
            };
            if (!string.Equals(rating, current.ContentRating, StringComparison.Ordinal)
                || languageChanged
                || !string.Equals(current.Synopsis, refreshed.Synopsis, StringComparison.Ordinal)
                || current.Trivia.Length != refreshed.Trivia.Length
                || !current.Trivia.Select(fact => fact.Text).SequenceEqual(refreshed.Trivia.Select(fact => fact.Text), StringComparer.Ordinal))
            {
                kept[index] = refreshed;
            }
        }

        kept.Sort((left, right) => string.Compare(left.Title, right.Title, StringComparison.OrdinalIgnoreCase));
        return new CatalogDocument
        {
            GeneratedAt = DateTimeOffset.UtcNow,
            Entries = kept.ToArray()
        };
    }

    public static bool SameShelf(CatalogDocument left, CatalogDocument right)
    {
        if (left.Entries.Length != right.Entries.Length)
        {
            return false;
        }

        for (var index = 0; index < left.Entries.Length; index++)
        {
            var a = left.Entries[index];
            var b = right.Entries[index];
            if (!string.Equals(a.Id, b.Id, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(a.Title, b.Title, StringComparison.Ordinal)
                || a.Year != b.Year
                || a.Kind != b.Kind
                || !string.Equals(a.ContentRating, b.ContentRating, StringComparison.Ordinal)
                || !string.Equals(a.Synopsis, b.Synopsis, StringComparison.Ordinal)
                || !string.Equals(a.PosterUrl, b.PosterUrl, StringComparison.Ordinal)
                || a.Trivia.Length != b.Trivia.Length
                || !(a.OriginalLanguages ?? []).SequenceEqual(b.OriginalLanguages ?? [], StringComparer.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    public static bool SameTitle(TitleEntry left, TitleEntry right)
    {
        if (!string.IsNullOrWhiteSpace(left.WikidataUrl)
            && string.Equals(left.WikidataUrl, right.WikidataUrl, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(left.Id, right.Id, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return left.Kind == right.Kind
            && Math.Abs(left.Year - right.Year) <= 1
            && TitleSearch.Key(left.Title) == TitleSearch.Key(right.Title);
    }

    public static string? PreserveRating(TitleEntry existing, TitleEntry incoming)
    {
        if (Known(existing.ContentRating) && !Known(incoming.ContentRating))
        {
            return existing.ContentRating;
        }

        if (!Known(existing.ContentRating) && Known(incoming.ContentRating))
        {
            return incoming.ContentRating;
        }

        return existing.ContentRating;
    }

    private static bool Known(string? rating) =>
        ContentRatings.IsTelevision(rating)
        || ContentRatings.Canonical(rating) is "G" or "PG" or "PG-13" or "R" or "NC-17";
}
