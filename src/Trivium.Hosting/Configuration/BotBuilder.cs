using Telegram.Bot.Types;

namespace Trivium.Hosting.Configuration;

/// <summary>Configures one bot inside <see cref="TriviumBuilder.AddBot"/>.</summary>
public sealed class BotBuilder
{
    private const int DefaultTooManyRequestsRetryCount = 3;
    private static readonly TimeSpan _defaultTooManyRequestsRetryThreshold = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan _maxTooManyRequestsRetryThreshold = TimeSpan.FromSeconds(int.MaxValue);

    private readonly List<string> _usernameAliases = [];

    /// <summary>Gets the chosen transport, or <see langword="null"/> when none was chosen yet.</summary>
    internal BotTransport? Transport { get; private set; }

    /// <summary>Gets the bot token, or <see langword="null"/> when none was supplied.</summary>
    internal string? Token { get; private set; }

    /// <summary>Gets the canonical username, or <see langword="null"/> when none was supplied.</summary>
    internal string? Username { get; private set; }

    /// <summary>Gets the additional usernames accepted for command mentions.</summary>
    internal IReadOnlyList<string> UsernameAliases => _usernameAliases;

    /// <summary>Gets how many automatic Telegram.Bot retries a 429 response may trigger.</summary>
    internal int TooManyRequestsRetryCount { get; private set; } = DefaultTooManyRequestsRetryCount;

    /// <summary>Gets the longest <c>retry_after</c> delay Telegram.Bot retries automatically.</summary>
    internal TimeSpan TooManyRequestsRetryThreshold { get; private set; } = _defaultTooManyRequestsRetryThreshold;

    /// <summary>Gets the webhook options, or <see langword="null"/> until <see cref="UseWebhook"/> is called.</summary>
    internal WebhookOptions? Webhook { get; private set; }

    /// <summary>
    /// Gets the webhook management options, or <see langword="null"/> until <see cref="UseWebhookManagement"/> is called.
    /// </summary>
    internal WebhookManagementOptions? WebhookManagement { get; private set; }

    /// <summary>
    /// Gets the command synchronization configuration, disabled until <see cref="WithCommandSync"/> is called.
    /// </summary>
    internal CommandSyncOptions CommandSync { get; private set; } = new(CommandSyncMode.None);

    /// <summary>Configures the bot to receive updates through long polling.</summary>
    /// <returns>This builder.</returns>
    public BotBuilder UsePolling()
    {
        Transport = BotTransport.Polling;

        return this;
    }

    /// <summary>Configures the bot to receive updates through the webhook endpoint.</summary>
    /// <param name="configure">Configures the required secret and the optional request limit.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="configure"/> is <see langword="null"/>.
    /// </exception>
    public BotBuilder UseWebhook(Action<WebhookOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var options = new WebhookOptions();

        configure(options);

        Transport = BotTransport.Webhook;
        Webhook = options;

        return this;
    }

    /// <summary>Registers the bot's Telegram webhook at startup and optionally removes it at shutdown.</summary>
    /// <param name="configure">Configures the URL and the registration options.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="configure"/> is <see langword="null"/>.
    /// </exception>
    public BotBuilder UseWebhookManagement(Action<WebhookManagementOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var options = new WebhookManagementOptions();

        configure(options);

        WebhookManagement = options;

        return this;
    }

    /// <summary>Explicitly disables the bot without removing its configuration.</summary>
    /// <returns>This builder.</returns>
    public BotBuilder UseNone()
    {
        Transport = BotTransport.None;

        return this;
    }

    /// <summary>
    /// Configures Telegram.Bot's built-in retry for <c>429 Too Many Requests</c> responses with a <c>retry_after</c>
    /// at or below the threshold. The defaults are three retries and sixty seconds.
    /// </summary>
    /// <param name="retryCount">The maximum number of automatic retries; zero disables automatic retry.</param>
    /// <param name="retryThreshold">The longest <c>retry_after</c> delay that is retried automatically.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="retryCount"/> is negative or <paramref name="retryThreshold"/> is negative or exceeds
    /// the supported seconds range.
    /// </exception>
    public BotBuilder WithTooManyRequestsRetry(int retryCount, TimeSpan retryThreshold)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(retryCount);

        if (retryThreshold < TimeSpan.Zero || retryThreshold > _maxTooManyRequestsRetryThreshold)
        {
            throw new ArgumentOutOfRangeException(
                nameof(retryThreshold),
                retryThreshold,
                "The retry threshold must be between zero and the maximum supported number of seconds.");
        }

        TooManyRequestsRetryCount = retryCount;
        TooManyRequestsRetryThreshold = retryThreshold;

        return this;
    }

    /// <summary>Sets the bot token the Telegram client is created from.</summary>
    /// <param name="token">The token in the <c>&lt;bot id&gt;:&lt;secret&gt;</c> form.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="token"/> is empty.</exception>
    public BotBuilder WithToken(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        Token = token;

        return this;
    }

    /// <summary>Sets the bot's canonical username, used to normalize <c>/command@username</c>.</summary>
    /// <param name="username">The username, with or without the leading <c>@</c>.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="username"/> is empty, contains <c>@</c> after the optional leading one, or contains
    /// whitespace.
    /// </exception>
    public BotBuilder WithUsername(string username)
    {
        Username = NormalizeUsername(username, nameof(username));

        return this;
    }

    /// <summary>
    /// Adds an additional username accepted for <c>/command@username</c>, such as the previous username during a rename.
    /// </summary>
    /// <param name="alias">The alias, with or without the leading <c>@</c>.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="alias"/> is empty, contains <c>@</c> after the optional leading one, or contains
    /// whitespace.
    /// </exception>
    public BotBuilder WithUsernameAlias(string alias)
    {
        var normalized = NormalizeUsername(alias, nameof(alias));

        if (!_usernameAliases.Contains(normalized, StringComparer.OrdinalIgnoreCase))
        {
            _usernameAliases.Add(normalized);
        }

        return this;
    }

    /// <summary>Synchronizes the generated command manifest with Telegram at startup.</summary>
    /// <param name="mode">How the generated manifest is synchronized.</param>
    /// <param name="scopes">The scopes to synchronize; when empty, the default scope is used.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="scopes"/> is <see langword="null"/>.</exception>
    public BotBuilder WithCommandSync(CommandSyncMode mode, params BotCommandScope[] scopes)
    {
        CommandSync = new CommandSyncOptions(mode, scopes);

        return this;
    }

    /// <summary>
    /// Adds language codes synchronized at startup for the generated command manifest, in addition to the default
    /// language and any languages declared by manifest entries. Call after <see cref="WithCommandSync"/>.
    /// </summary>
    /// <param name="languages">The two-letter ISO 639-1 language codes.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="languages"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown when a language is not a two-letter ISO 639-1 code.</exception>
    public BotBuilder WithCommandLanguages(params string[] languages)
    {
        ArgumentNullException.ThrowIfNull(languages);

        CommandSync = CommandSync.WithLanguages(languages);

        return this;
    }

    private static string NormalizeUsername(string username, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(username, paramName);

        var normalized = username.Trim();

        if (normalized.StartsWith('@'))
        {
            normalized = normalized[1..];
        }

        if (normalized.Length == 0 || normalized.Contains('@') || normalized.Any(char.IsWhiteSpace))
        {
            throw new ArgumentException(
                "A bot username must not be empty and must not contain '@' or whitespace.",
                paramName);
        }

        return normalized;
    }
}
