using Telegram.Bot.Exceptions;

namespace Trivium.Hosting.Polling;

/// <summary>
/// The retry schedule for polling errors: exponential from one second with a one-minute cap. A 429 uses Telegram's
/// <c>retry_after</c>; 401, 403 and 409 hold at the cap because a bad token, revoked access or another poller will not
/// clear on its own. Jitter spreads retries across bots that fail at the same time. A deferred update uses the same
/// exponential schedule without the Telegram-specific overrides.
/// </summary>
internal static class PollingRetryPolicy
{
    /// <summary>Gets the number of consecutive persistent failures that opens the circuit breaker.</summary>
    internal const int CircuitBreakerThreshold = 3;

    /// <summary>Gets the first retry delay.</summary>
    private static TimeSpan BaseDelay => TimeSpan.FromSeconds(1);

    /// <summary>Gets the longest retry delay.</summary>
    internal static TimeSpan MaxDelay => TimeSpan.FromSeconds(60);

    /// <summary>Gets how long after the last error consecutive retry state is reset.</summary>
    internal static TimeSpan RetryResetWindow => TimeSpan.FromMinutes(2);

    /// <summary>Gets the delay before the next polling attempt.</summary>
    /// <param name="consecutiveRetries">The number of retries since the last successful update, starting at one.</param>
    /// <param name="exception">The polling error.</param>
    /// <param name="jitter">A value in <c>[0, 1]</c>; up to twenty percent is added to the exponential delay.</param>
    /// <returns>The delay before the next attempt.</returns>
    internal static TimeSpan GetDelay(int consecutiveRetries, Exception exception, double jitter)
    {
        var special = exception is ApiRequestException api
            ? api.ErrorCode switch
            {
                401 or 403 or 409 => MaxDelay,
                429 when api.Parameters?.RetryAfter is { } retryAfter => TimeSpan.FromSeconds(Math.Max(1, retryAfter)),
                _ => (TimeSpan?)null
            }
            : null;

        return special ?? GetBackoff(consecutiveRetries, jitter);
    }

    /// <summary>Gets the delay before re-reading a deferred update.</summary>
    /// <param name="consecutiveDeferrals">The number of consecutive deferrals, starting at one.</param>
    /// <param name="jitter">A value in <c>[0, 1]</c>; up to twenty percent is added to the exponential delay.</param>
    /// <returns>The delay before the next attempt.</returns>
    internal static TimeSpan GetDeferredDelay(int consecutiveDeferrals, double jitter)
    {
        return GetBackoff(consecutiveDeferrals, jitter);
    }

    /// <summary>Returns whether the polling error is a persistent authentication or conflict failure.</summary>
    /// <param name="exception">The polling error.</param>
    /// <returns><see langword="true"/> for 401, 403 or 409 responses.</returns>
    private static bool IsPersistentFailure(Exception exception)
    {
        return exception is ApiRequestException { ErrorCode: 401 or 403 or 409 };
    }

    /// <summary>Updates the consecutive persistent-failure count for a polling error.</summary>
    /// <param name="consecutiveFailures">The current consecutive persistent-failure count.</param>
    /// <param name="exception">The polling error.</param>
    /// <returns>The next consecutive persistent-failure count.</returns>
    internal static int GetNextPersistentFailureCount(int consecutiveFailures, Exception exception)
    {
        return IsPersistentFailure(exception)
            ? consecutiveFailures + 1
            : 0;
    }

    /// <summary>Returns whether consecutive 401, 403 or 409 polling failures should stop the polling loop.</summary>
    /// <param name="consecutiveFailures">The number of consecutive persistent polling failures.</param>
    /// <param name="exception">The polling error.</param>
    /// <returns><see langword="true"/> when the circuit breaker should open.</returns>
    internal static bool ShouldOpenCircuit(int consecutiveFailures, Exception exception)
    {
        return consecutiveFailures >= CircuitBreakerThreshold && IsPersistentFailure(exception);
    }

    private static TimeSpan GetBackoff(int consecutiveRetries, double jitter)
    {
        var exponent = Math.Clamp(consecutiveRetries - 1, 0, 6);
        var seconds = BaseDelay.TotalSeconds * Math.Pow(2, exponent);
        var jittered = seconds * (1 + Math.Clamp(jitter, 0, 1) * 0.2);

        return TimeSpan.FromSeconds(Math.Min(jittered, MaxDelay.TotalSeconds));
    }
}
