using System.Net;

namespace Trivium.Hosting.Configuration;

/// <summary>Configures the webhook transport of one bot.</summary>
public sealed class WebhookOptions
{
    private const long DefaultMaxBodySizeBytes = 1024 * 1024;
    private const int DefaultMaxJsonDepth = 64;
    private const int DefaultQueueCapacity = 1000;
    private const int DefaultRetryAfterSeconds = 1;

    /// <summary>
    /// Gets or sets the secret Telegram sends in the <c>X-Telegram-Bot-Api-Secret-Token</c> header. The secret is
    /// required and must be 1-256 characters from <c>A-Z</c>, <c>a-z</c>, <c>0-9</c>, <c>_</c> and <c>-</c>.
    /// </summary>
    public string? Secret { get; set; }

    /// <summary>
    /// Gets or sets the previous secret accepted while the secret is rotated. The previous secret is accepted only until
    /// <see cref="PreviousSecretExpiresAt"/>; leave both properties unset to disable rotation. The default is
    /// <see langword="null"/>.
    /// </summary>
    public string? PreviousSecret { get; set; }

    /// <summary>
    /// Gets or sets the instant at which <see cref="PreviousSecret"/> stops being accepted. Required when
    /// <see cref="PreviousSecret"/> is set. Use an explicit UTC instant so the overlap window does not depend on the
    /// host's time zone. The default is <see langword="null"/>.
    /// </summary>
    public DateTimeOffset? PreviousSecretExpiresAt { get; set; }

    /// <summary>
    /// Gets the optional networks allowed to deliver updates. When the list is empty, every remote address is accepted;
    /// when it is not empty, a request from any other address is rejected with 403. This is defense-in-depth behind
    /// <see cref="Secret"/> and never replaces it. The remote address is the direct connection endpoint, so a host
    /// behind a proxy must configure <c>ForwardedHeadersMiddleware</c> with trusted proxies or networks.
    /// </summary>
    public IList<IPNetwork> AllowedNetworks { get; } = [];

    /// <summary>
    /// Gets or sets the maximum accepted request body size in bytes. The default is 1 MiB (1,048,576 bytes).
    /// </summary>
    public long MaxBodySizeBytes { get; set; } = DefaultMaxBodySizeBytes;

    /// <summary>
    /// Gets or sets the maximum JSON nesting depth accepted by the webhook reader. The default is 64 and the valid
    /// range is 1-1024; deeper payloads are rejected with 400.
    /// </summary>
    public int MaxJsonDepth { get; set; } = DefaultMaxJsonDepth;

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
