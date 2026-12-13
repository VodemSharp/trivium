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
    /// The dispatch verdict: <see cref="DispatchResult.Dispatched"/> after the pipeline,
    /// <see cref="DispatchResult.Failed"/> when an error handler handled a failure, or the transport acknowledgement an
    /// ingress filter asked for.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="update"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">The bot is not registered with the dispatcher.</exception>
    /// <exception cref="MalformedUpdateException">The update does not match its declared kind.</exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when the handler, a guard or middleware cancels; cancellation is never reported to the error handler.
    /// </exception>
    ValueTask<DispatchResult> DispatchAsync(BotId botId, Update update, CancellationToken ct);

    /// <summary>Dispatches one update, optionally skipping the ingress filters.</summary>
    /// <param name="botId">The bot that received the update.</param>
    /// <param name="update">The Telegram update.</param>
    /// <param name="ingressMode">
    /// <see cref="IngressMode.Run"/> to run the registered filters, or <see cref="IngressMode.Skip"/> when the caller
    /// already ran them.
    /// </param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>
    /// The dispatch verdict: <see cref="DispatchResult.Dispatched"/> after the pipeline,
    /// <see cref="DispatchResult.Failed"/> when an error handler handled a failure, or the transport acknowledgement an
    /// ingress filter asked for.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="update"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumConfigurationException">The bot is not registered with the dispatcher.</exception>
    /// <exception cref="MalformedUpdateException">The update does not match its declared kind.</exception>
    /// <exception cref="OperationCanceledException">
    /// Thrown when the handler, a guard or middleware cancels; cancellation is never reported to the error handler.
    /// </exception>
    ValueTask<DispatchResult> DispatchAsync(
        BotId botId,
        Update update,
        IngressMode ingressMode,
        CancellationToken ct);
}
