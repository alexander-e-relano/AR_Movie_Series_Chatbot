using System.Net.Http.Json;
using Marquee.Domain.Catalog;

namespace Marquee.App.Services;

public sealed class CatalogState : ITitleCatalog
{
    private InMemoryTitleCatalog _inner = new([]);

    public bool IsLoaded { get; private set; }

    public string? Error { get; private set; }

    public DateTimeOffset? GeneratedAt { get; private set; }

    public IReadOnlyList<TitleEntry> All => _inner.All;

    public CatalogFreshness? Freshness => GeneratedAt is null
        ? null
        : CatalogFreshness.From(new CatalogDocument { GeneratedAt = GeneratedAt.Value, Entries = All.ToArray() });

    public async Task LoadAsync(HttpClient http)
    {
        try
        {
            var document = await http.GetFromJsonAsync("data/catalog.json", CatalogJsonContext.Default.CatalogDocument);
            _inner = new InMemoryTitleCatalog(document?.Entries ?? []);
            GeneratedAt = document?.GeneratedAt;
            IsLoaded = true;
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
    }

    public TitleEntry? FindById(string id) => _inner.FindById(id);

    public TitleEntry? FindBestTitle(string query) => _inner.FindBestTitle(query);

    public TriviaFact? RandomFact(Random random, bool includeSpoilers = false) =>
        _inner.RandomFact(random, includeSpoilers);

    public (TitleEntry Entry, TriviaFact Fact)? RandomAttributedFact(Random random, bool includeSpoilers = false) =>
        _inner.RandomAttributedFact(random, includeSpoilers);
}
