using System.Globalization;
using System.Text.Json;

namespace Marquee.CatalogBuilder;

internal sealed class WikidataClient(CachedHttp http)
{
    public async Task<Dictionary<string, WdEntity>> FetchAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        var entities = new Dictionary<string, WdEntity>(StringComparer.OrdinalIgnoreCase);
        var pending = ids.Where(id => id.StartsWith('Q')).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        for (var index = 0; index < pending.Length; index += 40)
        {
            var batch = pending.Skip(index).Take(40).ToArray();
            Console.WriteLine($"Wikidata entities {Math.Min(index + batch.Length, pending.Length)}/{pending.Length}");
            var json = await GetEntitiesAsync(batch, "labels|claims", cancellationToken);
            if (json is null)
            {
                continue;
            }

            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("entities", out var root))
            {
                continue;
            }

            foreach (var entity in root.EnumerateObject())
            {
                if (entity.Value.TryGetProperty("missing", out _))
                {
                    continue;
                }

                entities[entity.Name] = Parse(entity.Name, entity.Value);
            }
        }

        return entities;
    }

    public async Task<Dictionary<string, string>> FetchLabelsAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken)
    {
        var labels = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var pending = ids.Where(id => id.StartsWith('Q')).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        for (var index = 0; index < pending.Length; index += 40)
        {
            var batch = pending.Skip(index).Take(40).ToArray();
            Console.WriteLine($"Wikidata labels {Math.Min(index + batch.Length, pending.Length)}/{pending.Length}");
            var json = await GetEntitiesAsync(batch, "labels", cancellationToken);
            if (json is null)
            {
                continue;
            }

            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("entities", out var root))
            {
                continue;
            }

            foreach (var entity in root.EnumerateObject())
            {
                var label = LabelOf(entity.Value);
                if (!string.IsNullOrWhiteSpace(label))
                {
                    labels[entity.Name] = label;
                }
            }
        }

        return labels;
    }

    private Task<string?> GetEntitiesAsync(IReadOnlyList<string> ids, string props, CancellationToken cancellationToken) =>
        http.PostAsync(
            "https://www.wikidata.org/w/api.php",
            new Dictionary<string, string>
            {
                ["action"] = "wbgetentities",
                ["format"] = "json",
                ["languages"] = "en",
                ["props"] = props,
                ["ids"] = string.Join('|', ids)
            },
            delayMs: 350,
            cancellationToken);

    private static WdEntity Parse(string id, JsonElement entity)
    {
        var claims = entity.TryGetProperty("claims", out var claimElement) ? claimElement : default;
        var years = Times(claims, "P577").Concat(Times(claims, "P580")).Where(year => year is >= 1888 and <= 2026).Distinct().ToArray();
        return new WdEntity(
            id,
            LabelOf(entity),
            Items(claims, "P31"),
            Items(claims, "P136"),
            Items(claims, "P57"),
            Items(claims, "P58"),
            Items(claims, "P161"),
            Items(claims, "P170"),
            Items(claims, "P86"),
            Items(claims, "P144"),
            Items(claims, "P449"),
            Items(claims, "P272"),
            Items(claims, "P915"),
            Items(claims, "P166"),
            Items(claims, "P1657"),
            years,
            Minutes(claims, "P2047"),
            Whole(claims, "P2437"),
            BoxOffice(claims),
            Items(claims, "P364"));
    }

    private static string? LabelOf(JsonElement entity)
    {
        if (entity.TryGetProperty("labels", out var labels)
            && labels.TryGetProperty("en", out var english)
            && english.TryGetProperty("value", out var value))
        {
            return value.GetString();
        }

        return null;
    }

    private static string[] Items(JsonElement claims, string property) =>
        Statements(claims, property)
            .Select(ItemId)
            .Where(id => id is not null)
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(12)
            .ToArray();

    private static int[] Times(JsonElement claims, string property) =>
        Statements(claims, property)
            .Select(YearOf)
            .Where(year => year is not null)
            .Select(year => year!.Value)
            .ToArray();

    private static int? Minutes(JsonElement claims, string property)
    {
        foreach (var statement in Statements(claims, property))
        {
            if (!Quantity(statement, out var amount, out var unit))
            {
                continue;
            }

            var minutes = unit switch
            {
                var value when value.EndsWith("Q7727", StringComparison.Ordinal) => (int)Math.Round(amount),
                var value when value.EndsWith("Q11574", StringComparison.Ordinal) => (int)Math.Round(amount / 60d),
                var value when value.EndsWith("Q25235", StringComparison.Ordinal) => (int)Math.Round(amount * 60d),
                _ => (int?)null
            };
            if (minutes is >= 5 and <= 300)
            {
                return minutes;
            }
        }

        return null;
    }

    private static int? Whole(JsonElement claims, string property)
    {
        foreach (var statement in Statements(claims, property))
        {
            if (Quantity(statement, out var amount, out _) && amount is >= 1 and <= 80)
            {
                return (int)Math.Round(amount);
            }
        }

        return null;
    }

    private static long? BoxOffice(JsonElement claims)
    {
        long? best = null;
        foreach (var statement in Statements(claims, "P2142"))
        {
            if (!Quantity(statement, out var amount, out var unit) || !unit.EndsWith("Q4917", StringComparison.Ordinal))
            {
                continue;
            }

            var dollars = (long)Math.Round(amount);
            if (dollars > 0 && (best is null || dollars > best))
            {
                best = dollars;
            }
        }

        return best;
    }

    private static IEnumerable<JsonElement> Statements(JsonElement claims, string property)
    {
        if (claims.ValueKind != JsonValueKind.Object || !claims.TryGetProperty(property, out var statements))
        {
            yield break;
        }

        var active = statements.EnumerateArray()
            .Where(statement => statement.TryGetProperty("rank", out var rank) && rank.GetString() != "deprecated")
            .ToArray();
        var preferred = active.Where(statement => statement.GetProperty("rank").GetString() == "preferred").ToArray();
        foreach (var statement in preferred.Length > 0 ? preferred : active)
        {
            yield return statement;
        }
    }

    private static string? ItemId(JsonElement statement)
    {
        if (!Value(statement, out var value) || value.ValueKind != JsonValueKind.Object || !value.TryGetProperty("id", out var id))
        {
            return null;
        }

        return id.GetString();
    }

    private static int? YearOf(JsonElement statement)
    {
        if (!Value(statement, out var value) || !value.TryGetProperty("time", out var timeElement))
        {
            return null;
        }

        var time = timeElement.GetString();
        if (time is null || time.Length < 5 || !int.TryParse(time.AsSpan(1, 4), NumberStyles.None, CultureInfo.InvariantCulture, out var year))
        {
            return null;
        }

        return year;
    }

    private static bool Quantity(JsonElement statement, out double amount, out string unit)
    {
        amount = 0;
        unit = "";
        if (!Value(statement, out var value) || !value.TryGetProperty("amount", out var amountElement))
        {
            return false;
        }

        unit = value.TryGetProperty("unit", out var unitElement) ? unitElement.GetString() ?? "" : "";
        return double.TryParse(amountElement.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out amount);
    }

    private static bool Value(JsonElement statement, out JsonElement value)
    {
        value = default;
        if (!statement.TryGetProperty("mainsnak", out var snak))
        {
            return false;
        }

        if (!snak.TryGetProperty("snaktype", out var snakType) || snakType.GetString() != "value")
        {
            return false;
        }

        return snak.TryGetProperty("datavalue", out var data) && data.TryGetProperty("value", out value);
    }
}
