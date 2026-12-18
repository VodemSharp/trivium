namespace Trivium.Telemetry;

/// <summary>The terminal outcome recorded for one update dispatch.</summary>
public enum UpdateOutcome
{
    /// <summary>The update was dispatched to its handler.</summary>
    Dispatched = 0,

    /// <summary>The update was acknowledged without dispatching it.</summary>
    Acknowledged = 1,

    /// <summary>The update was deferred without dispatching it.</summary>
    Deferred = 2,

    /// <summary>Dispatch or the handler reported a handled failure.</summary>
    Failed = 3,

    /// <summary>Dispatch was cancelled.</summary>
    Cancelled = 4,

    /// <summary>Dispatch failed outside the handled error path.</summary>
    Error = 5
}
