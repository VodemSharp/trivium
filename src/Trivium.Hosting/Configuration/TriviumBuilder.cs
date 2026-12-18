using System.Globalization;
using System.Net;
using Trivium.Exceptions;
using Trivium.Identifiers;

namespace Trivium.Hosting.Configuration;

/// <summary>Configures the bots and application options passed to <c>AddTrivium</c>.</summary>
public sealed class TriviumBuilder
{
    private static readonly TimeSpan _maxHandlerTimeout = TimeSpan.FromMilliseconds(uint.MaxValue - 1);

    private readonly List<BotDefinition> _bots = [];

    /// <summary>Adds one bot.</summary>
    /// <param name="name">The bot name routes are scoped with.</param>
    /// <param name="configure">Configures the bot's transport and token.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="name"/> is empty or already configured.
    /// </exception>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public TriviumBuilder AddBot(string name, Action<BotBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A bot name must not be empty.", nameof(name));
        }

        if (_bots.Any(bot => string.Equals(bot.Name, name, StringComparison.Ordinal)))
        {
            throw new ArgumentException($"A bot named '{name}' is already configured.", nameof(name));
        }

        var builder = new BotBuilder();

        configure(builder);

        _bots.Add(new BotDefinition(
            name,
            builder.Transport,
            builder.Token,
            builder.Username,
            builder.UsernameAliases,
            builder.CommandSync,
            builder.Webhook,
            builder.WebhookManagement,
            builder.TooManyRequestsRetryCount,
            builder.TooManyRequestsRetryThreshold));

        return this;
    }

    internal TriviumOptions Build()
    {
        if (_bots.Count == 0)
        {
            throw new TriviumConfigurationException("At least one bot must be configured.");
        }

        var bots = new BotOptions[_bots.Count];
        var ids = new Dictionary<BotId, string>();

        for (var index = 0; index < _bots.Count; index++)
        {
            var definition = _bots[index];
            var transport = RequireTransport(definition);
            var botId = ResolveBotId(definition, transport);

            ValidateWebhook(definition, transport);
            ValidateWebhookManagement(definition, transport);

            if (botId is { } id)
            {
                if (ids.TryGetValue(id, out var other))
                {
                    throw new TriviumConfigurationException(
                        $"Bots '{other}' and '{definition.Name}' use the same token id {id.Value}.");
                }

                ids.Add(id, definition.Name);
            }

            bots[index] = new BotOptions(
                definition.Name,
                transport,
                botId,
                definition.Token,
                definition.Username,
                ResolveAliases(definition),
                definition.CommandSync,
                definition.Webhook,
                definition.WebhookManagement,
                definition.TooManyRequestsRetryCount,
                definition.TooManyRequestsRetryThreshold);
        }

        return new TriviumOptions(bots);
    }

    private static string[] ResolveAliases(BotDefinition definition)
    {
        return [.. definition.UsernameAliases.Where(
            alias => !string.Equals(alias, definition.Username, StringComparison.OrdinalIgnoreCase))];
    }

    private static BotTransport RequireTransport(BotDefinition definition)
    {
        if (definition.Transport is not { } transport)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' has no transport configured; " +
                "call UsePolling(), UseWebhook(...) or UseNone().");
        }

        return transport;
    }

    private static BotId? ResolveBotId(BotDefinition definition, BotTransport transport)
    {
        if (definition.Token is { } token)
        {
            return ParseBotId(token, definition.Name);
        }

        if (transport is BotTransport.None)
        {
            return null;
        }

        throw new TriviumConfigurationException(
            $"Bot '{definition.Name}' has no token configured; call WithToken(...).");
    }

    private static void ValidateWebhook(BotDefinition definition, BotTransport transport)
    {
        if (transport is not BotTransport.Webhook)
        {
            return;
        }

        var webhook = definition.Webhook ?? throw new TriviumConfigurationException(
            $"Bot '{definition.Name}' uses the webhook transport but has no webhook options.");

        if (webhook.MaxBodySizeBytes <= 0)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' has a non-positive webhook body size limit.");
        }

        if (webhook.MaxJsonDepth is < 1 or > 1024)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' has a webhook JSON depth limit outside 1..1024.");
        }

        if (webhook.AckMode is AckMode.AfterEnqueue && webhook.QueueCapacity <= 0)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' has a non-positive webhook queue capacity.");
        }

        if (webhook.ConcurrencyLimit < 0)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' has a negative webhook concurrency limit.");
        }

        if (webhook.AckMode is AckMode.AfterEnqueue && webhook.ConcurrencyLimit > 0)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' sets a concurrency limit with AckMode.AfterEnqueue; use QueueCapacity instead.");
        }

        if (webhook.HandlerTimeout is { } handlerTimeout &&
            (handlerTimeout <= TimeSpan.Zero || handlerTimeout > _maxHandlerTimeout))
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' has a webhook handler timeout outside the supported range.");
        }

        if (webhook.RetryAfterSeconds < 0)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' has a negative webhook Retry-After value.");
        }

        if (webhook.Secret is not { } secret)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' uses the webhook transport but has no secret; set WebhookOptions.Secret.");
        }

        ValidateWebhookSecret(definition.Name, "webhook secret", secret);

        if (webhook.PreviousSecret is { } previousSecret)
        {
            ValidateWebhookSecret(definition.Name, "previous webhook secret", previousSecret);

            if (webhook.PreviousSecretExpiresAt is null)
            {
                throw new TriviumConfigurationException(
                    $"Bot '{definition.Name}' sets a previous webhook secret without PreviousSecretExpiresAt; " +
                    "set the rotation deadline or remove the previous secret.");
            }
        }
        else if (webhook.PreviousSecretExpiresAt is not null)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' sets PreviousSecretExpiresAt without a previous webhook secret.");
        }
    }

    private static void ValidateWebhookSecret(string botName, string propertyName, string secret)
    {
        // Telegram's secret_token format: 1-256 characters from A-Z, a-z, 0-9, '_' and '-'.
        if (secret.Length is < 1 or > 256 || secret.Any(static character => !IsWebhookSecretCharacter(character)))
        {
            throw new TriviumConfigurationException(
                $"Bot '{botName}' has an invalid {propertyName}; " +
                "use 1-256 characters from A-Z, a-z, 0-9, '_' and '-'.");
        }
    }

    private static bool IsWebhookSecretCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character is '_' or '-';
    }

    private static void ValidateWebhookManagement(BotDefinition definition, BotTransport transport)
    {
        if (definition.WebhookManagement is not { } management)
        {
            return;
        }

        if (transport is not BotTransport.Webhook)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' configures webhook management but does not use the webhook transport.");
        }

        if (string.IsNullOrWhiteSpace(management.Url) ||
            !Uri.TryCreate(management.Url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' has an invalid webhook URL; use an absolute HTTP or HTTPS URL.");
        }

        if (management.MaxConnections is < 1 or > 100)
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' has an invalid webhook connection limit; use 1-100.");
        }

        if (management.IpAddress is { } ipAddress && !IPAddress.TryParse(ipAddress, out _))
        {
            throw new TriviumConfigurationException(
                $"Bot '{definition.Name}' has an invalid webhook IP address.");
        }
    }

    private static BotId ParseBotId(string token, string botName)
    {
        var separator = token.IndexOf(':', StringComparison.Ordinal);

        if (separator <= 0 || separator == token.Length - 1)
        {
            throw new TriviumConfigurationException(
                $"Bot '{botName}' has a malformed token; expected '<bot id>:<secret>'.");
        }

        var prefix = token.AsSpan(0, separator);

        if (!long.TryParse(prefix, NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value <= 0)
        {
            throw new TriviumConfigurationException(
                $"Bot '{botName}' has a malformed token; the id before ':' must be a positive number.");
        }

        return new BotId(value);
    }

    private sealed class BotDefinition
    {
        internal string Name { get; }
        internal BotTransport? Transport { get; }
        internal string? Token { get; }
        internal string? Username { get; }
        internal IReadOnlyList<string> UsernameAliases { get; }
        internal CommandSyncOptions CommandSync { get; }
        internal WebhookOptions? Webhook { get; }
        internal WebhookManagementOptions? WebhookManagement { get; }
        internal int TooManyRequestsRetryCount { get; }
        internal TimeSpan TooManyRequestsRetryThreshold { get; }

        internal BotDefinition(
            string name,
            BotTransport? transport,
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
            Token = token;
            Username = username;
            UsernameAliases = usernameAliases;
            CommandSync = commandSync;
            Webhook = webhook;
            WebhookManagement = webhookManagement;
            TooManyRequestsRetryCount = retryCount;
            TooManyRequestsRetryThreshold = retryThreshold;
        }
    }
}
