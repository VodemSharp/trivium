using Telegram.Bot.Exceptions;

namespace Trivium.Hosting.Polling;

/// <summary>
/// The retry schedule for polling errors: exponential from one second with a one-minute cap. A 429 uses Telegram's
/// <c>retry_after</c>; a 401 or 409 holds at the cap because a bad token or another poller will not clear on its own.
/// Jitter spreads retries across bots that fail at the same time.
/// </summary>
internal static class PollingRetryPolicy
{
    /// <summary>Gets the first retry delay.</summary>
    private static TimeSpan BaseDelay => TimeSpan.FromSeconds(1);

    /// <summary>Gets the longest retry delay.</summary>
    internal static TimeSpan MaxDelay => TimeSpan.FromSeconds(60);

    /// <summary>Gets the delay before the next polling attempt.</summary>
    /// <param name="consecutiveFailures">The number of failures since the last successful update, starting at one.</param>
    /// <param name="exception">The polling error.</param>
    /// <param name="jitter">A value in <c>[0, 1]</c>; up to twenty percent is added to the exponential delay.</param>
    /// <returns>The delay before the next attempt.</returns>
    internal static TimeSpan GetDelay(int consecutiveFailures, Exception exception, double jitter)
    {
        if (exception is ApiRequestException api)
        {
            switch (api.ErrorCode)
            {
                case 401:
                case 409:
                    return MaxDelay;
                case 429 when api.Parameters?.RetryAfter is { } retryAfter:
                    return TimeSpan.FromSeconds(Math.Max(1, retryAfter));
            }
        }

        var exponent = Math.Clamp(consecutiveFailures - 1, 0, 6);
        var seconds = BaseDelay.TotalSeconds * Math.Pow(2, exponent);
        var jittered = seconds * (1 + Math.Clamp(jitter, 0, 1) * 0.2);

        return TimeSpan.FromSeconds(Math.Min(jittered, MaxDelay.TotalSeconds));
    }
}
