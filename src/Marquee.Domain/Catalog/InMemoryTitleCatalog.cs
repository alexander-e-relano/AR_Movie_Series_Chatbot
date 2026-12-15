namespace Marquee.Domain.Catalog;

public sealed class InMemoryTitleCatalog : ITitleCatalog
{
    private readonly IReadOnlyList<TitleEntry> _entries;
    private readonly Dictionary<string, TitleEntry> _byId;

    public InMemoryTitleCatalog(IEnumerable<TitleEntry> entries)
    {
        _entries = entries.OrderBy(entry => entry.Title, StringComparer.OrdinalIgnoreCase).ToArray();
        _byId = new Dictionary<string, TitleEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in _entries)
        {
            _byId[entry.Id] = entry;
        }
    }

    public IReadOnlyList<TitleEntry> All => _entries;

    public TitleEntry? FindById(string id) =>
        _byId.TryGetValue(id, out var entry) ? entry : null;

    public TitleEntry? FindBestTitle(string query) => TitleSearch.FindBest(_entries, query);

    public TriviaFact? RandomFact(Random random, bool includeSpoilers = false)
    {
        var facts = _entries
            .SelectMany(entry => entry.Trivia.Select(fact => (entry, fact)))
            .Where(pair => includeSpoilers || !pair.fact.Spoiler)
            .ToArray();
        if (facts.Length == 0)
        {
            return null;
        }

        return facts[random.Next(facts.Length)].fact;
    }

    public (TitleEntry Entry, TriviaFact Fact)? RandomAttributedFact(Random random, bool includeSpoilers = false)
    {
        var facts = _entries
            .SelectMany(entry => entry.Trivia.Select(fact => (entry, fact)))
            .Where(pair => includeSpoilers || !pair.fact.Spoiler)
            .ToArray();
        if (facts.Length == 0)
        {
            return null;
        }

        var pick = facts[random.Next(facts.Length)];
        return (pick.entry, pick.fact);
    }
}
