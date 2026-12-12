namespace Trivium.Hosting.Bots;

/// <summary>
/// Starts, stops and restarts one bot's transport while the host keeps running, without touching the other bots. A bot
/// that is already in the requested state is left unchanged, so the operations are safe to call repeatedly and
/// concurrently. Bots without a managed polling transport cannot be controlled through this contract. Use it after the
/// host has started, so the identity service has resolved usernames and materialized the dispatchers.
/// </summary>
public interface IBotLifecycle
{
    /// <summary>Gets whether the bot's transport is currently running.</summary>
    /// <param name="botName">The bot name registered with <c>AddBot</c>.</param>
    /// <returns><see langword="true"/> when the transport is running; otherwise, <see langword="false"/>.</returns>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="botName"/> is empty.</exception>
    /// <exception cref="Trivium.Exceptions.TriviumConfigurationException">
    /// Thrown when the bot is not registered with a managed polling transport.
    /// </exception>
    bool IsRunning(string botName);

    /// <summary>Starts the bot's transport if it is not already running.</summary>
    /// <param name="botName">The bot name registered with <c>AddBot</c>.</param>
    /// <param name="ct">The cancellation token that cancels the start operation.</param>
    /// <returns>A task that completes when the transport has started.</returns>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="botName"/> is empty.</exception>
    /// <exception cref="Trivium.Exceptions.TriviumConfigurationException">
    /// Thrown when the bot is not registered with a managed polling transport.
    /// </exception>
    ValueTask StartAsync(string botName, CancellationToken ct);

    /// <summary>Stops the bot's transport and drains its in-flight update.</summary>
    /// <param name="botName">The bot name registered with <c>AddBot</c>.</param>
    /// <param name="ct">The cancellation token that cancels the wait for the drain.</param>
    /// <returns>A task that completes when the transport has stopped.</returns>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="botName"/> is empty.</exception>
    /// <exception cref="Trivium.Exceptions.TriviumConfigurationException">
    /// Thrown when the bot is not registered with a managed polling transport.
    /// </exception>
    ValueTask StopAsync(string botName, CancellationToken ct);

    /// <summary>Stops the bot's transport and starts it again.</summary>
    /// <param name="botName">The bot name registered with <c>AddBot</c>.</param>
    /// <param name="ct">The cancellation token that cancels the operation.</param>
    /// <returns>A task that completes when the transport has restarted.</returns>
    /// <exception cref="System.ArgumentException">Thrown when <paramref name="botName"/> is empty.</exception>
    /// <exception cref="Trivium.Exceptions.TriviumConfigurationException">
    /// Thrown when the bot is not registered with a managed polling transport.
    /// </exception>
    ValueTask RestartAsync(string botName, CancellationToken ct);
}
