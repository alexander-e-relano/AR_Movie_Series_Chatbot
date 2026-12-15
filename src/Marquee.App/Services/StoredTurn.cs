using System.Text.Json.Serialization;
using Marquee.Domain.Catalog;

namespace Marquee.App.Services;

public sealed class StoredTurn
{
    public required string Role { get; init; }

    public required string Text { get; init; }

    public string[] TitleIds { get; init; } = [];

    public TitleEntry[] Extras { get; init; } = [];

    public TriviaFact[] Facts { get; init; } = [];

    public bool IsRedirect { get; init; }

    public string? FactTitle { get; init; }

    public string? FactTitleId { get; init; }

    public string? MemeMediaId { get; init; }

    public string? MemeProvider { get; init; }

    public string? MemeAttribution { get; init; }

    public string? MemeAlt { get; init; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
[JsonSerializable(typeof(StoredTurn[]))]
[JsonSerializable(typeof(TitleEntry))]
[JsonSerializable(typeof(TriviaFact))]
internal partial class SessionJsonContext : JsonSerializerContext;
