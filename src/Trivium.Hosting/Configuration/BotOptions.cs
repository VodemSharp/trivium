using Trivium.Identifiers;

namespace Trivium.Hosting.Configuration;

/// <summary>The validated configuration of one bot.</summary>
public sealed class BotOptions
{
    /// <summary>Gets the token the Telegram client is created from, when one was configured.</summary>
    internal string? Token { get; }

    /// <summary>Gets the bot name routes are scoped with.</summary>
    public string Name { get; }

    /// <summary>Gets the transport the bot uses.</summary>
    public BotTransport Transport { get; }

    /// <summary>
    /// Gets the numeric bot identifier derived from the token prefix, or <see langword="null"/> when the bot has no
    /// token (a disabled bot that only reserves a name).
    /// </summary>
    public BotId? BotId { get; }

    /// <summary>Gets the canonical username, or <see langword="null"/> when none was configured.</summary>
    public string? Username { get; }

    /// <summary>Gets the additional usernames accepted for <c>/command@username</c> normalization.</summary>
    public IReadOnlyList<string> UsernameAliases { get; }

    /// <summary>Gets the command synchronization configuration.</summary>
    public CommandSyncOptions CommandSync { get; }

    /// <summary>
    /// Gets the webhook configuration, or <see langword="null"/> when the bot does not use the webhook transport.
    /// </summary>
    public WebhookOptions? Webhook { get; }

    /// <summary>
    /// Gets the webhook management configuration, or <see langword="null"/> when the bot does not manage its webhook.
    /// </summary>
    public WebhookManagementOptions? WebhookManagement { get; }

    /// <summary>Gets the maximum number of automatic Telegram.Bot retries for a 429 response.</summary>
    public int TooManyRequestsRetryCount { get; }

    /// <summary>Gets the longest <c>retry_after</c> delay that Telegram.Bot retries automatically.</summary>
    public TimeSpan TooManyRequestsRetryThreshold { get; }

    internal BotOptions(
        string name,
        BotTransport transport,
        BotId? botId,
        string? token,
        string? username,
        IReadOnlyList<string> usernameAliases,
        CommandSyncOptions commandSync,
        WebhookOptions? webhook,
        WebhookManagementOptions? webhookManagement,
        int retryCount,
        TimeSpan retryThreshold)
    {
        Name = name;
        Transport = transport;
        BotId = botId;
        Username = username;
        UsernameAliases = [.. usernameAliases];
        CommandSync = commandSync;
        Webhook = webhook;
        WebhookManagement = webhookManagement;
        TooManyRequestsRetryCount = retryCount;
        TooManyRequestsRetryThreshold = retryThreshold;
        Token = token;
    }
}
