using Telegram.Bot.Exceptions;

namespace Trivium.Hosting.Polling;

/// <summary>
/// The retry schedule for polling errors: exponential from one second with a one-minute cap. A 429 uses Telegram's
/// <c>retry_after</c>; a 401 or 409 holds at the cap because a bad token or another poller will not clear on its own.
/// Jitter spreads retries across bots that fail at the same time. A deferred update uses the same exponential schedule
/// without the Telegram-specific overrides.
/// </summary>
internal static class PollingRetryPolicy
{
    /// <summary>Gets the first retry delay.</summary>
    private static TimeSpan BaseDelay => TimeSpan.FromSeconds(1);

    /// <summary>Gets the longest retry delay.</summary>
    internal static TimeSpan MaxDelay => TimeSpan.FromSeconds(60);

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
                401 or 409 => MaxDelay,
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

    private static TimeSpan GetBackoff(int consecutiveRetries, double jitter)
    {
        var exponent = Math.Clamp(consecutiveRetries - 1, 0, 6);
        var seconds = BaseDelay.TotalSeconds * Math.Pow(2, exponent);
        var jittered = seconds * (1 + Math.Clamp(jitter, 0, 1) * 0.2);

        return TimeSpan.FromSeconds(Math.Min(jittered, MaxDelay.TotalSeconds));
    }
}
