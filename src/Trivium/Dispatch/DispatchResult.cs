namespace Trivium.Dispatch;

/// <summary>The verdict the dispatcher returns to the transport.</summary>
public enum DispatchResult
{
    /// <summary>
    /// The update ran through the pipeline, or was deliberately skipped because no route matched or a guard denied it;
    /// the transport should acknowledge it.
    /// </summary>
    Dispatched,

    /// <summary>An ingress filter handled the update elsewhere; the transport should acknowledge it.</summary>
    Acknowledged,

    /// <summary>An ingress filter could not run the update now; the transport should retry it later.</summary>
    Deferred,

    /// <summary>
    /// The pipeline reported an error to the configured error handler; the transport should retry the update when it can.
    /// </summary>
    Failed
}
