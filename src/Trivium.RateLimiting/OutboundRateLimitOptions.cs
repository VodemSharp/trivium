using System.Diagnostics.CodeAnalysis;

namespace Trivium.RateLimiting;

/// <summary>
/// Configures the Telegram-aware in-memory outbound limiter. The defaults follow Telegram's free broadcast
/// guidelines: about 30 requests per second in aggregate, at most one request per second per private chat and 20
/// requests per minute per group. Paid broadcasts can raise the aggregate limit up to 1000 per second.
/// </summary>
[SuppressMessage(
    "ReSharper",
    "PropertyCanBeMadeInitOnly.Global",
    Justification = "Options binding assigns properties after construction.")]
public sealed class OutboundRateLimitOptions
{
    /// <summary>
    /// Gets or sets the maximum number of outbound requests across all chats for one bot in
    /// <see cref="AggregatePeriod"/>. The default is 30.
    /// </summary>
    public int AggregateLimit { get; set; } = 30;

    /// <summary>Gets or sets the aggregate window. The default is one second.</summary>
    public TimeSpan AggregatePeriod { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>Gets or sets the maximum number of requests to one private chat in <see cref="PrivateChatPeriod"/>.
    /// The default is 1.</summary>
    public int PrivateChatLimit { get; set; } = 1;

    /// <summary>Gets or sets the private-chat window. The default is one second.</summary>
    public TimeSpan PrivateChatPeriod { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Gets or sets the maximum number of requests to one group, supergroup or channel target in
    /// <see cref="GroupPeriod"/>. The default is 20.
    /// </summary>
    public int GroupLimit { get; set; } = 20;

    /// <summary>Gets or sets the group window. The default is one minute.</summary>
    public TimeSpan GroupPeriod { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets or sets how many requests may wait for a slot before the limiter rejects further requests with
    /// <see cref="Trivium.Hosting.RateLimiting.OutboundRateLimitResult.Rejected"/>. The default is 100; zero rejects
    /// immediately instead of waiting.
    /// </summary>
    public int QueueLimit { get; set; } = 100;

    /// <summary>
    /// Gets or sets the maximum number of per-chat windows kept in memory for one bot. The default is 10,000; the
    /// oldest chat window is evicted when the capacity is reached.
    /// </summary>
    public int ChatCapacity { get; set; } = 10_000;
}
