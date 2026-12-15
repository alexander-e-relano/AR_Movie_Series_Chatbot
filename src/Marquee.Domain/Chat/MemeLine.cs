namespace Marquee.Domain.Chat;

public sealed record MemeLine(
    string Quote,
    string Work,
    string? Speaker,
    string? MediaId = null,
    string Provider = GiphyMedia.None,
    string Attribution = GiphyMedia.NoClipNote,
    bool Adult = false);
