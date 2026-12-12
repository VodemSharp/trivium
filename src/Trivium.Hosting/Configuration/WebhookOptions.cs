namespace Trivium.Hosting.Configuration;

/// <summary>Configures the webhook transport of one bot.</summary>
public sealed class WebhookOptions
{
    private const long DefaultMaxBodySizeBytes = 1024 * 1024;

    /// <summary>
    /// Gets or sets the secret Telegram sends in the <c>X-Telegram-Bot-Api-Secret-Token</c> header. The secret is
    /// required and must be 1-256 characters from <c>A-Z</c>, <c>a-z</c>, <c>0-9</c>, <c>_</c> and <c>-</c>.
    /// </summary>
    public string? Secret { get; set; }

    /// <summary>
    /// Gets or sets the maximum accepted request body size in bytes. The default is 1 MiB (1,048,576 bytes).
    /// </summary>
    public long MaxBodySizeBytes { get; set; } = DefaultMaxBodySizeBytes;
}
