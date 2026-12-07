namespace Trivium.Dispatch;

/// <summary>What the ingress pipeline should do with an update.</summary>
public enum IngressOutcome
{
    /// <summary>Dispatch the update through routing and the handler pipeline.</summary>
    Continue,

    /// <summary>The update was handled elsewhere; stop and let the transport acknowledge it.</summary>
    Acknowledge,

    /// <summary>The update cannot run now; stop and let the transport retry it later.</summary>
    Defer
}
