using Telegram.Bot.Types;
using Trivium.Exceptions;
using Trivium.Identifiers;

namespace Trivium.Dispatch;

/// <summary>
/// Runs one update through the pipeline: resolve the envelope, match a route, evaluate guards, run middleware and invoke
/// the handler, all inside a scope that lives for that update.
/// </summary>
public interface IUpdateDispatcher
{
    /// <summary>Dispatches one update.</summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="update">The Telegram update.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>
    /// The dispatch verdict: <see cref="DispatchResult.Dispatched"/> after the pipeline, or the transport acknowledgement
    /// an ingress filter asked for.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="update"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">The bot is not registered with the dispatcher.</exception>
    /// <exception cref="MalformedUpdateException">The update does not match its declared kind.</exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when the handler, a guard or middleware cancels; cancellation is never reported to the error handler.
    /// </exception>
    ValueTask<DispatchResult> DispatchAsync(BotId botId, Update update, CancellationToken ct);
}
