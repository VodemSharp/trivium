using Trivium;
using Trivium.Identifiers;
using Trivium.Updates;

namespace Trivium.Bot.Template.Persistence;

/// <summary>Identifies one conversation flow owned by a bot, user and chat.</summary>
public readonly record struct ConversationStateKey(BotId BotId, UserId UserId, long ChatId, string StateKey)
{
    /// <summary>Creates a key from the update context.</summary>
    public static ConversationStateKey CreateFromUpdate(TriviumContext ctx, string stateKey)
    {
        ArgumentNullException.ThrowIfNull(ctx);
        ArgumentException.ThrowIfNullOrWhiteSpace(stateKey);

        if (ctx.Envelope.Actor is not UserActor user)
        {
            throw new InvalidOperationException("Conversation state requires a user actor.");
        }

        return new ConversationStateKey(
            ctx.Envelope.BotId,
            user.UserId,
            ctx.Envelope.Chat?.Id ?? 0,
            stateKey);
    }
}
