namespace Trivium.Hosting.RateLimiting;

/// <summary>The outcome of asking an outbound rate limiter to admit one request.</summary>
public enum OutboundRateLimitResult
{
    /// <summary>The request may proceed.</summary>
    Acquired = 0,

    /// <summary>The request was not admitted because the limiter's wait queue is full.</summary>
    Rejected = 1
}
