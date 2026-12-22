using System.Text.Json;

namespace Marquee.Domain.Catalog;

public sealed record WatchlistImport(bool Ok, string[] Ids, string? Error);

public static class WatchlistJson
{
    public static string Export(IEnumerable<string> ids) =>
        JsonSerializer.Serialize(
            new WatchlistFile(ids.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()),
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

    public static WatchlistImport Parse(string? json, IReadOnlySet<string> shelfIds)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new WatchlistImport(false, [], "That file is empty. Choose a watchlist JSON file.");
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            var raw = ReadIds(document.RootElement);
            if (raw is null)
            {
                return new WatchlistImport(false, [], "That file is not a watchlist. It needs a list of title ids.");
            }

            var ids = raw
                .Where(id => shelfIds.Contains(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            return new WatchlistImport(true, ids, null);
        }
        catch (JsonException)
        {
            return new WatchlistImport(false, [], "That file is not valid JSON.");
        }
    }

    public static (string[] Ids, int Added, int Already) Merge(IReadOnlyList<string> current, IEnumerable<string> incoming)
    {
        var next = current.ToList();
        var added = 0;
        var already = 0;
        foreach (var id in incoming)
        {
            if (Watchlist.Contains(next, id))
            {
                already++;
                continue;
            }

            next.Insert(0, id);
            added++;
        }

        return (next.ToArray(), added, already);
    }

    private static List<string>? ReadIds(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return ReadArray(root);
        }

        if (root.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (TryArray(root, "ids", out var ids))
        {
            return ReadArray(ids);
        }

        if (TryArray(root, "titles", out var titles))
        {
            var found = new List<string>();
            foreach (var item in titles.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } text)
                {
                    found.Add(text);
                }
                else if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("id", out var id) && id.GetString() is { Length: > 0 } value)
                {
                    found.Add(value);
                }
            }

            return found;
        }

        return null;
    }

    private static bool TryArray(JsonElement root, string name, out JsonElement array)
    {
        foreach (var property in root.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind == JsonValueKind.Array)
            {
                array = property.Value;
                return true;
            }
        }

        array = default;
        return false;
    }

    private static List<string> ReadArray(JsonElement array)
    {
        var ids = new List<string>();
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } text)
            {
                ids.Add(text.Trim());
            }
            else if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("id", out var id) && id.GetString() is { Length: > 0 } value)
            {
                ids.Add(value.Trim());
            }
        }

        return ids;
    }

    private sealed record WatchlistFile(string[] Ids);
}
