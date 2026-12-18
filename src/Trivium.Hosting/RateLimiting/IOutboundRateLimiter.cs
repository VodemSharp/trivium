namespace Trivium.Hosting.RateLimiting;

/// <summary>
/// Coordinates outbound Telegram Bot API requests for a bot. Implementations decide whether a request may proceed now,
/// wait until a limit allows it, or reject it with <see cref="OutboundRateLimitResult.Rejected"/> when their wait queue
/// is full. Implementations must be safe for concurrent calls and scope state per bot.
/// </summary>
public interface IOutboundRateLimiter
{
    /// <summary>Waits until the outbound request may be sent or rejects it when the wait queue is full.</summary>
    /// <param name="request">The outbound request.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns><see cref="OutboundRateLimitResult.Acquired"/> when the request may proceed; otherwise rejected.</returns>
    ValueTask<OutboundRateLimitResult> AcquireAsync(OutboundRequest request, CancellationToken ct);
}
