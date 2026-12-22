using System.Text.Json;
using Marquee.Domain.Catalog;
using Microsoft.JSInterop;

namespace Marquee.App.Services;

public sealed class WatchlistStore(IJSRuntime js)
{
    public const string Key = "marquee.watchlist";

    private readonly List<string> _ids = [];
    private bool _loaded;

    public IReadOnlyList<string> Ids => _ids;

    public event Action? Changed;

    public bool Contains(string? id) => Watchlist.Contains(_ids, id);

    public async Task LoadAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        try
        {
            var json = await js.InvokeAsync<string?>("marqueeStore.read", Key);
            if (!string.IsNullOrWhiteSpace(json))
            {
                var stored = JsonSerializer.Deserialize<string[]>(json) ?? [];
                _ids.Clear();
                _ids.AddRange(stored.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase));
            }
        }
        catch (JsonException)
        {
            _ids.Clear();
        }

        Changed?.Invoke();
    }

    public async Task ReplaceAsync(IEnumerable<string> ids)
    {
        _ids.Clear();
        _ids.AddRange(ids.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase));
        await SaveAsync();
        Changed?.Invoke();
    }

    public async Task ToggleAsync(string id)
    {
        var next = Watchlist.Toggle(_ids, id);
        _ids.Clear();
        _ids.AddRange(next);
        await SaveAsync();
        Changed?.Invoke();
    }

    private async Task SaveAsync() =>
        await js.InvokeVoidAsync("marqueeStore.write", Key, JsonSerializer.Serialize(_ids));
}
