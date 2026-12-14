using Telegram.Bot.Types;
using Trivium.Identifiers;

namespace Trivium.Dispatch;

/// <summary>
/// Runs before routing on every transport. Filters see the bot, the raw update and the token, but no update context;
/// a filter that throws therefore escapes to the transport instead of reaching the error handler.
/// </summary>
public interface IUpdateIngressFilter
{
    /// <summary>Filters the raw update.</summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="update">The raw Telegram update.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>
    /// The outcome; the first outcome other than <see cref="IngressOutcome.Continue"/> stops the update.
    /// </returns>
    ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct);

    /// <summary>
    /// Marks the update as handled after a successful dispatch. The default implementation does nothing.
    /// </summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="update">The raw Telegram update.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when the filter has recorded the completion.</returns>
    ValueTask CompleteAsync(BotId botId, Update update, CancellationToken ct)
    {
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Releases the update after a failed dispatch, cancellation or a rejected enqueue, so a retry is not treated as a
    /// duplicate. The default implementation does nothing.
    /// </summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="update">The raw Telegram update.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when the filter has released the update.</returns>
    ValueTask AbandonAsync(BotId botId, Update update, CancellationToken ct)
    {
        return ValueTask.CompletedTask;
    }
}
