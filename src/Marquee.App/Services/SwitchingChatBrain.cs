using System.Text;
using Marquee.Domain.Chat;

namespace Marquee.App.Services;

public sealed class SwitchingChatBrain(RulesChatBrain rules, HttpClient http) : IChatBrain
{
    public ChatReply Reply(ChatRequest request) => rules.Reply(request);

    public async Task<ChatReply> ReplyAsync(ChatRequest request, CancellationToken cancellationToken = default)
    {
        var grounded = rules.Reply(request);
        if (GeminiGate.ShouldSkipRemote(GeminiKey.Value, grounded))
        {
            return grounded;
        }

        try
        {
            using var message = new HttpRequestMessage(
                HttpMethod.Post,
                $"https://generativelanguage.googleapis.com/v1beta/models/{GeminiGate.Model}:generateContent?key={Uri.EscapeDataString(GeminiKey.Value)}");
            message.Content = new StringContent(Prompt(grounded), Encoding.UTF8, "application/json");
            using var response = await http.SendAsync(message, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (GeminiGate.ShouldFallBack(GeminiKey.Value, (int)response.StatusCode, body))
            {
                return grounded;
            }

            var prose = GeminiGate.ReadCandidate(body);
            if (!GeminiGate.IsGrounded(prose, grounded) || !KeepsSynopsis(grounded, prose))
            {
                return grounded;
            }

            return grounded with { Text = prose! };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            return grounded;
        }
    }

    private static bool KeepsSynopsis(ChatReply reply, string? prose)
    {
        if (reply.Intent != IntentKind.AboutTitle || reply.Titles.Length == 0 || string.IsNullOrWhiteSpace(prose))
        {
            return reply.Intent != IntentKind.AboutTitle;
        }

        var synopsis = reply.Titles[0].Synopsis.Trim();
        var slice = synopsis.Length <= 48 ? synopsis : synopsis[..48];
        return prose.Contains(slice, StringComparison.Ordinal);
    }

    private static string Prompt(ChatReply reply)
    {
        var titles = string.Join(
            "\n",
            reply.Titles.Select(title => $"- {title.Title} ({title.Year}), rating {title.ContentRating ?? "unknown"}. {Trim(title.Synopsis)}"));
        var facts = string.Join("\n", reply.Facts.Select(fact => $"- {fact.Text} Source: {fact.SourceUrl}"));
        var text = Json(Instructions(reply, titles, facts));
        return "{\"contents\":[{\"role\":\"user\",\"parts\":[{\"text\":" + text + "}]}],\"generationConfig\":{\"temperature\":0.4,\"maxOutputTokens\":400}}";
    }

    private static string Instructions(ChatReply reply, string titles, string facts) =>
        "You are Mr. Poopybutthole, the night clerk. Rewrite the draft in his voice: warm, a little professorial, playful, he/him. " +
        (reply.Intent == IntentKind.AboutTitle
            ? "This is a synopsis question. Lead with the title's synopsis, copied from the draft, before any other sentence. Do not replace the synopsis with trivia. "
            : "Write two or three sentences only. Name the given titles, and do not paste their synopses or turn them into a list. ") +
        "Use only the titles, ratings, synopses, and sourced facts given here. Do not add titles, trivia, quotes, spoilers, or links. " +
        "Do not mention adult-rated titles that are not in the list. Stay on movies and television. " +
        "If the draft already says he does not know, keep that refusal.\n\n" +
        "Draft:\n" + reply.Text + "\n\nTitles:\n" + titles + "\n\nFacts:\n" + facts;

    private static string Trim(string text) => text.Length <= 320 ? text : text[..320];

    private static string Json(string text) => System.Text.Json.JsonSerializer.Serialize(text);
}
