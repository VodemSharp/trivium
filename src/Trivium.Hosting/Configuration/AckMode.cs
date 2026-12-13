namespace Trivium.Hosting.Configuration;

/// <summary>How the webhook acknowledges an update.</summary>
public enum AckMode
{
    /// <summary>Return 200 only after the handler completes.</summary>
    AfterProcess = 0,

    /// <summary>
    /// Enqueue into a bounded channel and return 200; a background dispatcher processes the update. The queue is in
    /// memory: acknowledged updates are lost on a crash and are not retried by Telegram. Requires
    /// <c>AddTriviumWebhook()</c>.
    /// </summary>
    AfterEnqueue
}
