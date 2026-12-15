using System.Text.Json.Serialization;

namespace Marquee.Domain.Catalog;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true,
    UseStringEnumConverter = true)]
[JsonSerializable(typeof(CatalogDocument))]
[JsonSerializable(typeof(TitleEntry))]
[JsonSerializable(typeof(TriviaFact))]
public partial class CatalogJsonContext : JsonSerializerContext;
