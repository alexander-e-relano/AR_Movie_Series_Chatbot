namespace Marquee.Domain.Chat;

/// <summary>
/// Conversation engine. v1 is the rules brain. A later brain can call a model and the same catalog tools.
/// </summary>
public interface IChatBrain
{
    ChatReply Reply(ChatRequest request);
}
