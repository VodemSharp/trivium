using Telegram.Bot.Types.Enums;

namespace Trivium.Hosting.Configuration;

/// <summary>Configures how the bot's Telegram webhook is registered and removed.</summary>
public sealed class WebhookManagementOptions
{
    /// <summary>
    /// Gets or sets the public URL Telegram sends updates to. The URL is required and must be absolute; HTTPS is
    /// required except for a loopback URL in the Development environment.
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// Gets or sets the update types to subscribe to. When <see langword="null"/>, the application's allowed updates are
    /// used.
    /// </summary>
    public IReadOnlyList<UpdateType>? AllowedUpdates { get; set; }

    /// <summary>Gets or sets whether Telegram drops pending updates when the webhook is set or deleted.</summary>
    public bool DropPendingUpdates { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of simultaneous webhook connections, from 1 to 100. When
    /// <see langword="null"/>, Telegram's default is used.
    /// </summary>
    public int? MaxConnections { get; set; }

    /// <summary>
    /// Gets or sets whether startup calls <c>SetWebhook</c> unconditionally, overwriting any existing webhook and
    /// reapplying the configured settings even when the registered URL is unchanged. When <see langword="false"/>, an
    /// existing webhook is skipped: a matching URL is adopted as managed without calling <c>SetWebhook</c>, and a
    /// different URL is left untouched. The default is <see langword="false"/>.
    /// </summary>
    public bool OverwriteExisting { get; set; }

    /// <summary>
    /// Gets or sets whether the webhook is deleted when the host shuts down. A webhook that points to another URL is
    /// never deleted.
    /// </summary>
    public bool DeleteOnShutdown { get; set; }

    /// <summary>Gets or sets the fixed IP address Telegram uses instead of resolving the URL, when required.</summary>
    public string? IpAddress { get; set; }

    /// <summary>Gets or sets the path to a public key certificate for a self-signed webhook, when required.</summary>
    public string? CertificatePath { get; set; }
}
