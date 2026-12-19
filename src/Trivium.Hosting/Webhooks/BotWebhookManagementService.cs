using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Exceptions;
using Trivium.Hosting.Configuration;

namespace Trivium.Hosting.Webhooks;

/// <summary>
/// Registers the Telegram webhook of every bot that opts into webhook management, and deletes it at shutdown when
/// configured. A webhook that points to another URL is left untouched and is never deleted.
/// </summary>
internal sealed partial class BotWebhookManagementService(
    TriviumOptions options,
    Func<string, IReadOnlyList<UpdateType>> getAllowedUpdates,
    IServiceProvider provider,
    IHostEnvironment? environment,
    ILogger<BotWebhookManagementService> logger) : IHostedService
{
    private readonly HashSet<string> _managed = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public async Task StartAsync(CancellationToken ct)
    {
        foreach (var bot in options.Bots)
        {
            if (bot.Transport is not BotTransport.Webhook ||
                bot.BotId is null ||
                bot.Webhook is not { } webhook ||
                bot.WebhookManagement is not { } management)
            {
                continue;
            }

            await RegisterAsync(bot, webhook, management, ct);
        }
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken ct)
    {
        foreach (var bot in options.Bots)
        {
            if (!_managed.Contains(bot.Name) ||
                bot.WebhookManagement is not { DeleteOnShutdown: true } management)
            {
                continue;
            }

            var client = provider.GetRequiredKeyedService<ITelegramBotClient>(bot.Name);

            try
            {
                await client.DeleteWebhook(management.DropPendingUpdates, ct);
                LogDeleted(logger, bot.Name);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                LogDeleteFailed(logger, bot.Name, exception);
            }
        }

        _managed.Clear();
    }

    private async Task RegisterAsync(
        BotOptions bot,
        WebhookOptions webhook,
        WebhookManagementOptions management,
        CancellationToken ct)
    {
        var url = management.Url ?? throw new TriviumConfigurationException(
            $"Bot '{bot.Name}' uses webhook management but has no URL.");

        ValidateUrl(bot, new Uri(url, UriKind.Absolute));

        if (!management.OverwriteExisting)
        {
            var current = await ReadWebhookInfoAsync(bot, ct);

            if (!string.IsNullOrEmpty(current.Url))
            {
                if (string.Equals(current.Url, url, StringComparison.Ordinal))
                {
                    _managed.Add(bot.Name);
                    LogAlreadyRegistered(logger, bot.Name);
                }
                else
                {
                    LogForeignWebhook(logger, bot.Name);
                }

                return;
            }
        }

        var allowedUpdates = management.AllowedUpdates ?? getAllowedUpdates(bot.Name);

        await SetWebhookAsync(bot, webhook, management, url, allowedUpdates, ct);

        _managed.Add(bot.Name);
        LogRegistered(logger, bot.Name);
    }

    private async Task<WebhookInfo> ReadWebhookInfoAsync(BotOptions bot, CancellationToken ct)
    {
        var client = provider.GetRequiredKeyedService<ITelegramBotClient>(bot.Name);

        try
        {
            return await client.GetWebhookInfo(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new TriviumConfigurationException(
                $"Bot '{bot.Name}' could not read its webhook status.",
                exception);
        }
    }

    private async Task SetWebhookAsync(
        BotOptions bot,
        WebhookOptions webhook,
        WebhookManagementOptions management,
        string url,
        IReadOnlyList<UpdateType> allowedUpdates,
        CancellationToken ct)
    {
        var client = provider.GetRequiredKeyedService<ITelegramBotClient>(bot.Name);

        FileStream? certificateStream = null;

        try
        {
            var certificate = OpenCertificate(management, out certificateStream);

            await client.SetWebhook(
                url,
                certificate: certificate,
                ipAddress: management.IpAddress,
                maxConnections: management.MaxConnections,
                allowedUpdates: allowedUpdates,
                dropPendingUpdates: management.DropPendingUpdates,
                secretToken: webhook.Secret,
                cancellationToken: ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (TriviumConfigurationException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new TriviumConfigurationException(
                $"Bot '{bot.Name}' could not register its webhook.",
                exception);
        }
        finally
        {
            if (certificateStream is not null)
            {
                await certificateStream.DisposeAsync();
            }
        }
    }

    private static InputFileStream? OpenCertificate(
        WebhookManagementOptions management,
        out FileStream? stream)
    {
        stream = null;

        if (management.CertificatePath is not { } path)
        {
            return null;
        }

        try
        {
            stream = File.OpenRead(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new TriviumConfigurationException(
                $"The webhook certificate '{path}' could not be read.",
                exception);
        }

        return new InputFileStream(stream, Path.GetFileName(path));
    }

    private void ValidateUrl(BotOptions bot, Uri uri)
    {
        if (string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal))
        {
            return;
        }

        if (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) &&
            uri.IsLoopback &&
            environment?.IsDevelopment() is true)
        {
            return;
        }

        throw new TriviumConfigurationException(
            $"Bot '{bot.Name}' has a non-HTTPS webhook URL; HTTPS is required unless the URL is loopback in Development.");
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "WebhookRegistered",
        Level = LogLevel.Information,
        Message = "Registered the webhook for bot {BotName}.")]
    private static partial void LogRegistered(ILogger logger, string botName);

    [LoggerMessage(
        EventId = 2,
        EventName = "WebhookAlreadyRegistered",
        Level = LogLevel.Information,
        Message = "Bot {BotName} already points at the configured webhook; skipping registration.")]
    private static partial void LogAlreadyRegistered(ILogger logger, string botName);

    [LoggerMessage(
        EventId = 5,
        EventName = "WebhookRegisteredElsewhere",
        Level = LogLevel.Warning,
        Message = "Bot {BotName} has a different webhook registered; skipping because OverwriteExisting is not set.")]
    private static partial void LogForeignWebhook(ILogger logger, string botName);

    [LoggerMessage(
        EventId = 3,
        EventName = "WebhookDeleted",
        Level = LogLevel.Information,
        Message = "Deleted the webhook for bot {BotName}.")]
    private static partial void LogDeleted(ILogger logger, string botName);

    [LoggerMessage(
        EventId = 4,
        EventName = "WebhookDeleteFailed",
        Level = LogLevel.Warning,
        Message = "Could not delete the webhook for bot {BotName}; the host is still shutting down.")]
    private static partial void LogDeleteFailed(ILogger logger, string botName, Exception exception);
}
