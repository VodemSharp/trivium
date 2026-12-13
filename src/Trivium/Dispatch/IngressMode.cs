namespace Trivium.Dispatch;

/// <summary>Controls whether the dispatcher runs the registered ingress filters.</summary>
public enum IngressMode
{
    /// <summary>The dispatcher runs the ingress filters before routing.</summary>
    Run = 0,

    /// <summary>The caller already ran the ingress filters; the dispatcher skips them.</summary>
    Skip
}
