using System.Text.Json;
using System.Text.RegularExpressions;

namespace Marquee.Domain.Chat;

public static partial class GeminiGate
{
    public const string Model = "gemini-3.5-flash-lite";

    public static bool HasKey(string? apiKey) => !string.IsNullOrWhiteSpace(apiKey);

    public static bool ShouldSkipRemote(string? apiKey, ChatReply rules) =>
        !HasKey(apiKey) || rules.IsRedirect || !rules.KnowsAnswer;

    public static bool ShouldFallBack(string? apiKey, int statusCode, string? body)
    {
        if (!HasKey(apiKey))
        {
            return true;
        }

        if (statusCode is 429 or 403 or >= 500 || statusCode is < 200 or >= 300)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return true;
        }

        return body.Contains("RESOURCE_EXHAUSTED", StringComparison.OrdinalIgnoreCase)
            || body.Contains("quota", StringComparison.OrdinalIgnoreCase)
            || body.Contains("\"error\"", StringComparison.OrdinalIgnoreCase);
    }

    public static string? ReadCandidate(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            if (!document.RootElement.TryGetProperty("candidates", out var candidates))
            {
                return null;
            }

            foreach (var candidate in candidates.EnumerateArray())
            {
                if (candidate.TryGetProperty("finishReason", out var finish)
                    && string.Equals(finish.GetString(), "MAX_TOKENS", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!candidate.TryGetProperty("content", out var content)
                    || !content.TryGetProperty("parts", out var parts))
                {
                    continue;
                }

                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var text) && text.GetString() is { Length: > 0 } value)
                    {
                        var cleaned = StripEmphasis(value);
                        return cleaned.Length == 0 ? null : cleaned;
                    }
                }
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    public static string StripEmphasis(string text) =>
        text.Replace("**", "", StringComparison.Ordinal).Replace("*", "", StringComparison.Ordinal).Trim();

    public static bool IsGrounded(string? prose, ChatReply source)
    {
        if (string.IsNullOrWhiteSpace(prose) || prose.Length > 1600)
        {
            return false;
        }

        var ending = prose.TrimEnd();
        if (ending.EndsWith('*') || ending.EndsWith('_') || ending.EndsWith('`'))
        {
            return false;
        }

        var context = source.Text + "\n"
            + string.Join('\n', source.Facts.Select(fact => fact.Text + " " + fact.SourceUrl))
            + "\n"
            + string.Join('\n', source.Titles.Select(title => title.Title + " " + title.Synopsis));
        foreach (Match quote in Quoted().Matches(prose))
        {
            if (!context.Contains(quote.Groups[1].Value, StringComparison.Ordinal))
            {
                return false;
            }
        }

        foreach (Match url in Url().Matches(prose))
        {
            if (!context.Contains(url.Value, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    [GeneratedRegex("\"([^\"]{8,})\"")]
    private static partial Regex Quoted();

    [GeneratedRegex(@"https?://[^\s)>\]]+")]
    private static partial Regex Url();
}
