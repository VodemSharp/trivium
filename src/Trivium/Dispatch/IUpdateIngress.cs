using Telegram.Bot.Types;
using Trivium.Identifiers;

namespace Trivium.Dispatch;

/// <summary>Runs the registered ingress filters in order before dispatch.</summary>
public interface IUpdateIngress
{
    /// <summary>Runs every filter until one stops the update.</summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="update">The raw Telegram update.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>
    /// The first outcome other than <see cref="IngressOutcome.Continue"/>, or
    /// <see cref="IngressOutcome.Continue"/> when every filter continues.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="update"/> is <see langword="null"/>.</exception>
    ValueTask<IngressOutcome> RunAsync(BotId botId, Update update, CancellationToken ct);

    /// <summary>Lets every filter mark the update as handled after a successful dispatch.</summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="update">The raw Telegram update.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when every filter has recorded the completion.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="update"/> is <see langword="null"/>.</exception>
    ValueTask CompleteAsync(BotId botId, Update update, CancellationToken ct)
    {
        return ValueTask.CompletedTask;
    }

    /// <summary>
    /// Lets every filter release the update after a failed dispatch, cancellation or a rejected enqueue, so a retry is
    /// not treated as a duplicate.
    /// </summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="update">The raw Telegram update.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when every filter has released the update.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="update"/> is <see langword="null"/>.</exception>
    ValueTask AbandonAsync(BotId botId, Update update, CancellationToken ct)
    {
        return ValueTask.CompletedTask;
    }
}
