namespace Trivium.Telemetry;

/// <summary>The deduplication result or failure recorded for one ingress claim.</summary>
public enum DeduplicationOutcome
{
    /// <summary>The deduplicator accepted the update.</summary>
    Accepted = 0,

    /// <summary>The deduplicator reported a completed duplicate.</summary>
    Duplicate = 1,

    /// <summary>Another delivery currently holds the claim.</summary>
    InProgress = 2,

    /// <summary>The claim was cancelled.</summary>
    Cancelled = 3,

    /// <summary>The deduplication backend failed and the claim degraded to fail-open.</summary>
    Error = 4,

    /// <summary>The deduplicator returned an unrecognized result.</summary>
    Unknown = 5
}
