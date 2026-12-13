namespace Trivium.Hosting.Configuration;

/// <summary>Configures the webhook transport of one bot.</summary>
public sealed class WebhookOptions
{
    private const long DefaultMaxBodySizeBytes = 1024 * 1024;
    private const int DefaultQueueCapacity = 1000;
    private const int DefaultRetryAfterSeconds = 1;

    /// <summary>
    /// Gets or sets the secret Telegram sends in the <c>X-Telegram-Bot-Api-Secret-Token</c> header. The secret is
    /// required and must be 1-256 characters from <c>A-Z</c>, <c>a-z</c>, <c>0-9</c>, <c>_</c> and <c>-</c>.
    /// </summary>
    public string? Secret { get; set; }

    /// <summary>
    /// Gets or sets the maximum accepted request body size in bytes. The default is 1 MiB (1,048,576 bytes).
    /// </summary>
    public long MaxBodySizeBytes { get; set; } = DefaultMaxBodySizeBytes;

    /// <summary>
    /// Gets or sets how the endpoint acknowledges an update. The default is <see cref="AckMode.AfterProcess"/>.
    /// <see cref="AckMode.AfterEnqueue"/> acknowledges before processing and is lossy on a crash.
    /// </summary>
    public AckMode AckMode { get; set; } = AckMode.AfterProcess;

    /// <summary>
    /// Gets or sets the capacity of the enqueue channel when <see cref="AckMode"/> is <see cref="AckMode.AfterEnqueue"/>.
    /// The default is 1000; a full queue returns 503. Queued updates live in memory and are lost on a crash.
    /// </summary>
    public int QueueCapacity { get; set; } = DefaultQueueCapacity;

    /// <summary>
    /// Gets or sets the maximum number of <see cref="AckMode.AfterProcess"/> updates handled concurrently. The default 0
    /// means unlimited; when the limit is reached the endpoint returns 503. The endpoint needs
    /// <c>AddTriviumWebhook()</c> when a limit is set.
    /// </summary>
    public int ConcurrencyLimit { get; set; }

    /// <summary>
    /// Gets or sets the timeout for one webhook handler. When set, the handler token is canceled after the timeout; an
    /// <see cref="AckMode.AfterProcess"/> update returns 500 and a queued update is logged and dropped. The default
    /// <see langword="null"/> means no timeout.
    /// </summary>
    public TimeSpan? HandlerTimeout { get; set; }

    /// <summary>
    /// Gets or sets the advisory <c>Retry-After</c> header value in seconds for 409, 500 and 503 responses. The default
    /// is 1; 0 omits the header.
    /// </summary>
    public int RetryAfterSeconds { get; set; } = DefaultRetryAfterSeconds;
}
