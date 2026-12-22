using System.Text.Json;
using Marquee.Domain.Catalog;
using Marquee.Domain.Chat;
using Marquee.Domain.Recommend;
using Microsoft.JSInterop;

namespace Marquee.App.Services;

public sealed class ChatSession(
    IJSRuntime js,
    IChatBrain brain,
    ITitleCatalog catalog,
    IRecommendationEngine engine,
    ViewerPreferences preferences,
    WatchlistStore watchlist,
    TvmazeLookup lookup)
{
    private readonly List<ChatTurn> _turns = [];
    private bool _loaded;

    public IReadOnlyList<ChatTurn> Turns => _turns;

    public bool IsBusy { get; private set; }

    public event Action? Changed;

    public async Task LoadAsync()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        try
        {
            var json = await js.InvokeAsync<string?>("marqueeSession.get", "marquee.chat");
            if (!string.IsNullOrWhiteSpace(json))
            {
                var stored = JsonSerializer.Deserialize(json, SessionJsonContext.Default.StoredTurnArray) ?? [];
                foreach (var turn in stored)
                {
                    var extras = turn.Extras.ToDictionary(entry => entry.Id, StringComparer.OrdinalIgnoreCase);
                    var titles = turn.TitleIds
                        .Select(id => catalog.FindById(id) ?? (extras.TryGetValue(id, out var extra) ? extra : null))
                        .Where(entry => entry is not null)
                        .Cast<TitleEntry>()
                        .ToArray();
                    _turns.Add(new ChatTurn
                    {
                        Role = turn.Role,
                        Text = turn.Text,
                        Titles = titles,
                        Facts = turn.Facts,
                        IsRedirect = turn.IsRedirect,
                        FactTitle = turn.FactTitle,
                        FactTitleId = turn.FactTitleId,
                        MemeMediaId = turn.MemeMediaId,
                        MemeProvider = turn.MemeProvider,
                        MemeAttribution = turn.MemeAttribution,
                        MemeAlt = turn.MemeAlt
                    });
                }
            }
        }
        catch (JsonException)
        {
            _turns.Clear();
        }

        if (_turns.Count == 0)
        {
            _turns.Add(new ChatTurn { Role = "clerk", Text = Persona.Welcome });
            await SaveAsync();
        }

        Changed?.Invoke();
    }

    public async Task SendAsync(string message)
    {
        var text = message.Trim();
        if (text.Length == 0 || IsBusy)
        {
            return;
        }

        IsBusy = true;
        _turns.Add(new ChatTurn { Role = "you", Text = text });
        Changed?.Invoke();
        try
        {
            await watchlist.LoadAsync();
            var reply = await brain.ReplyAsync(new ChatRequest
            {
                Message = text,
                SpoilersRevealed = preferences.SpoilersRevealed,
                IncludeAdult = preferences.IncludeAdult,
                ShownTitleIds = _turns.SelectMany(turn => turn.Titles).Select(title => title.Id).Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                WatchlistIds = watchlist.Ids
            });
            if (!reply.KnowsAnswer && !string.IsNullOrWhiteSpace(reply.UnresolvedTitle))
            {
                var live = await lookup.FindAsync(reply.UnresolvedTitle);
                if (live is not null)
                {
                    reply = LiveReply(reply, live);
                }
            }

            _turns.Add(new ChatTurn
            {
                Role = "clerk",
                Text = reply.Text,
                Titles = reply.Titles,
                Facts = reply.Facts,
                IsRedirect = reply.IsRedirect,
                FactTitle = reply.FactTitle,
                FactTitleId = reply.FactTitleId,
                MemeMediaId = reply.MemeMediaId,
                MemeProvider = reply.MemeProvider,
                MemeAttribution = reply.MemeAttribution,
                MemeAlt = reply.MemeAlt
            });
            await SaveAsync();
        }
        finally
        {
            IsBusy = false;
            Changed?.Invoke();
        }
    }

    private ChatReply LiveReply(ChatReply original, TitleEntry live)
    {
        var similar = original.Intent == IntentKind.MoreLike
            ? engine.MoreLike(live, new RecommendationQuery { IncludeAdult = preferences.IncludeAdult }, 4).ToArray()
            : [];
        var titles = similar.Length == 0 ? new[] { live } : new[] { live }.Concat(similar).ToArray();
        return original with
        {
            KnowsAnswer = true,
            Text = ReplyTemplates.LiveSeries(live.Title),
            Titles = titles,
            Facts = []
        };
    }

    private async Task SaveAsync()
    {
        var stored = _turns.Select(turn => new StoredTurn
        {
            Role = turn.Role,
            Text = turn.Text,
            TitleIds = turn.Titles.Select(title => title.Id).ToArray(),
            Extras = turn.Titles.Where(title => catalog.FindById(title.Id) is null).ToArray(),
            Facts = turn.Facts,
            IsRedirect = turn.IsRedirect,
            FactTitle = turn.FactTitle,
            FactTitleId = turn.FactTitleId,
            MemeMediaId = turn.MemeMediaId,
            MemeProvider = turn.MemeProvider,
            MemeAttribution = turn.MemeAttribution,
            MemeAlt = turn.MemeAlt
        }).ToArray();
        var json = JsonSerializer.Serialize(stored, SessionJsonContext.Default.StoredTurnArray);
        await js.InvokeVoidAsync("marqueeSession.set", "marquee.chat", json);
    }
}
