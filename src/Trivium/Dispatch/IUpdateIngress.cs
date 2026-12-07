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
}
