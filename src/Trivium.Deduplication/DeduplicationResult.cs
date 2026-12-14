namespace Trivium.Deduplication;

/// <summary>The verdict for starting one delivery of an update.</summary>
public enum DeduplicationResult
{
    /// <summary>No live entry exists; the delivery may run and now holds the lease.</summary>
    Accepted = 0,

    /// <summary>The update completed inside the deduplication window; do not run it again.</summary>
    Duplicate = 1,

    /// <summary>Another delivery holds a live lease; retry later.</summary>
    InProgress = 2
}
