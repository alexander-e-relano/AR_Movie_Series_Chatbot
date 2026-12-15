using Microsoft.JSInterop;

namespace Marquee.App.Services;

public sealed class ViewerPreferences(IJSRuntime js)
{
    public bool SpoilersRevealed { get; private set; }

    public bool IncludeAdult { get; private set; }

    public event Action? Changed;

    public async Task LoadAsync()
    {
        SpoilersRevealed = await js.InvokeAsync<string?>("marqueeSession.get", "marquee.spoilers") == "1";
        IncludeAdult = await js.InvokeAsync<string?>("marqueeSession.get", "marquee.adult") == "1";
        Changed?.Invoke();
    }

    public async Task SetSpoilersAsync(bool value)
    {
        SpoilersRevealed = value;
        await js.InvokeVoidAsync("marqueeSession.set", "marquee.spoilers", value ? "1" : "0");
        Changed?.Invoke();
    }

    public async Task SetAdultAsync(bool value)
    {
        IncludeAdult = value;
        await js.InvokeVoidAsync("marqueeSession.set", "marquee.adult", value ? "1" : "0");
        Changed?.Invoke();
    }
}
