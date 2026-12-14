namespace Trivium.Deduplication;

/// <summary>Configures deduplication lease, retention and the in-memory capacity.</summary>
public sealed class DeduplicationOptions
{
    private const int DefaultCapacity = 100_000;

    /// <summary>
    /// Gets or sets how long an in-flight entry stays claimed before another delivery may reclaim it. The default is
    /// five minutes; set it above the handler timeout so a slow handler is not reclaimed while it runs.
    /// </summary>
    public TimeSpan Lease { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Gets or sets how long a completed entry is remembered. The default is seven days; use at least Telegram's retry
    /// window.
    /// </summary>
    public TimeSpan Window { get; set; } = TimeSpan.FromDays(7);

    /// <summary>
    /// Gets or sets the maximum number of entries kept by the in-memory implementation. The default is 100,000; when
    /// the limit is reached the entry with the earliest expiry is evicted.
    /// </summary>
    public int Capacity { get; set; } = DefaultCapacity;
}
