using Trivium.Identifiers;
using Trivium.Updates;

namespace Trivium.Sample.Checkout.ValueObjects;

/// <summary>
/// Identifies one conversation flow. A <see langword="null"/> <see cref="ChatId"/> stores a user-global flow; a real
/// chat or topic id scopes the flow to that chat.
/// </summary>
/// <param name="BotId">The bot that owns the state.</param>
/// <param name="UserId">The user the flow belongs to.</param>
/// <param name="ChatId">The chat or topic id, or <see langword="null"/> for a user-global flow.</param>
/// <param name="StateKey">The flow name, allowing several parallel flows for the same user.</param>
internal readonly record struct ConversationStateKey(
    BotId BotId,
    UserId UserId,
    ChatId? ChatId,
    ConversationStateName StateKey)
{
    /// <summary>Creates a key from the update envelope.</summary>
    /// <param name="envelope">The update envelope.</param>
    /// <param name="stateKey">The flow name.</param>
    /// <param name="userGlobal">Whether to leave the chat id unset for a user-global flow.</param>
    /// <returns>The state key.</returns>
    internal static ConversationStateKey CreateFromUpdate(
        UpdateEnvelope envelope,
        ConversationStateName stateKey,
        bool userGlobal = false)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        if (envelope.Actor is not UserActor user)
        {
            throw new InvalidOperationException("Conversation state requires a user actor.");
        }

        ChatId? chatId = userGlobal || envelope.Chat is null
            ? null
            : new ChatId(envelope.Chat.Id);

        return new ConversationStateKey(envelope.BotId, user.UserId, chatId, stateKey);
    }
}
