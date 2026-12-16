using Trivium.Identifiers;
using Trivium.Updates;

namespace Trivium.Sample.Postgres.Models;

/// <summary>
/// Identifies one conversation flow. A zero <see cref="ChatId"/> stores a user-global flow; a real chat or topic id
/// scopes the flow to that chat.
/// </summary>
/// <param name="BotId">The bot that owns the state.</param>
/// <param name="UserId">The user the flow belongs to.</param>
/// <param name="ChatId">The chat or topic id, or zero for a user-global flow.</param>
/// <param name="StateKey">The flow name, allowing several parallel flows for the same user.</param>
public readonly record struct ConversationStateKey(
    BotId BotId,
    UserId UserId,
    long ChatId,
    ConversationStateName StateKey)
{
    /// <summary>Creates a key from the update context.</summary>
    /// <param name="ctx">The update context.</param>
    /// <param name="stateKey">The flow name.</param>
    /// <param name="userGlobal">Whether to use zero chat id for a user-global flow.</param>
    /// <returns>The state key.</returns>
    public static ConversationStateKey FromUpdate(
        TriviumContext ctx,
        ConversationStateName stateKey,
        bool userGlobal = false)
    {
        ArgumentNullException.ThrowIfNull(ctx);

        if (ctx.Envelope.Actor is not UserActor user)
        {
            throw new InvalidOperationException("Conversation state requires a user actor.");
        }

        var chatId = userGlobal ? 0 : ctx.Envelope.Chat?.Id ?? 0;

        return new ConversationStateKey(ctx.Envelope.BotId, user.UserId, chatId, stateKey);
    }
}
