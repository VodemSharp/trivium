namespace Trivium.Updates;

/// <summary>
/// The transport that delivered an update to Trivium.
/// </summary>
public enum UpdateSource
{
    /// <summary>The update arrived through long polling.</summary>
    Polling,

    /// <summary>The update arrived through the ASP.NET Core webhook endpoint.</summary>
    Webhook,

    /// <summary>The update was dispatched in-process, typically by a test.</summary>
    InProcess
}
