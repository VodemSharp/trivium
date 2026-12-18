using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;
using Trivium.AspNetCore.Webhooks;
using Trivium.Dispatch;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;
using Trivium.Identifiers;
using Trivium.Telemetry;

namespace Trivium.AspNetCore;

/// <summary>The request pipeline for one Telegram webhook update.</summary>
internal static partial class TriviumWebhookEndpoint
{
    /// <summary>The header Telegram uses to send the configured secret.</summary>
    internal const string SecretHeader = "X-Telegram-Bot-Api-Secret-Token";

    /// <summary>Handles one webhook request.</summary>
    /// <param name="context">The HTTP context.</param>
    /// <returns>A task that completes when the request is handled.</returns>
    internal static async Task HandleAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var services = context.RequestServices;
        var loggerFactory = services.GetRequiredService<ILoggerFactory>();
        var logger = loggerFactory.CreateLogger("Trivium.AspNetCore.Webhook");

        if (!TryResolveBot(context, out var bot))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var webhook = bot.Webhook ?? throw new InvalidOperationException("A webhook bot must have webhook options.");
        using var webhookActivity = TriviumTelemetry.StartWebhookActivity(
            bot.BotId?.Value ?? 0,
            bot.Name,
            updateId: 0);

        if (!HasValidSecret(context, bot, webhook, logger))
        {
            return;
        }

        if (!IsAllowedAddress(context, bot, webhook, logger))
        {
            return;
        }

        if (!context.Request.HasJsonContentType())
        {
            context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
            return;
        }

        var maxBodySize = webhook.MaxBodySizeBytes;

        if (context.Request.ContentLength is { } contentLength && contentLength > maxBodySize)
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return;
        }

        var sizeFeature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();

        if (sizeFeature is { IsReadOnly: false })
        {
            var serverLimit = sizeFeature.MaxRequestBodySize;

            if (serverLimit is null || serverLimit > maxBodySize)
            {
                sizeFeature.MaxRequestBodySize = maxBodySize;
            }
        }

        Update? update;
        var documentOptions = new JsonDocumentOptions
        {
            MaxDepth = webhook.MaxJsonDepth
        };

        try
        {
            var parse = JsonDocument.ParseAsync(
                context.Request.Body,
                documentOptions,
                context.RequestAborted);

            using var document = await parse;
            var deserialize = document.RootElement.Deserialize(JsonBotSerializerContext.Default.Update);

            update = deserialize;
        }
        catch (JsonException)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        if (update is null)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        TriviumTelemetry.SetWebhookUpdateId(webhookActivity, update.Id);

        var botId = bot.BotId ?? throw new InvalidOperationException("A webhook bot must have a bot id.");
        var lifetime = services.GetRequiredService<IHostApplicationLifetime>();

        if (webhook.AckMode is AckMode.AfterEnqueue)
        {
            var ingress = services.GetService<IUpdateIngress>();
            var outcome = ingress is null
                ? IngressOutcome.Continue
                : await ingress.RunAsync(botId, update, lifetime.ApplicationStopping);

            var status = outcome switch
            {
                IngressOutcome.Acknowledge => StatusCodes.Status200OK,
                IngressOutcome.Defer => StatusCodes.Status409Conflict,
                _ => (int?)null
            };

            if (status is { } value)
            {
                context.Response.StatusCode = value;

                if (outcome is IngressOutcome.Defer)
                {
                    SetRetryAfter(context, webhook);
                }

                return;
            }

            var queue = services.GetRequiredKeyedService<WebhookDispatchQueue>(bot.Name);

            if (!queue.TryEnqueue(botId, update))
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                SetRetryAfter(context, webhook);

                if (ingress is not null)
                {
                    await ingress.AbandonAsync(botId, update, CancellationToken.None);
                }

                return;
            }

            context.Response.StatusCode = StatusCodes.Status200OK;
            return;
        }

        var dispatcher = services.GetRequiredKeyedService<IUpdateDispatcher>(bot.Name);
        var timeProvider = services.GetService<TimeProvider>() ?? TimeProvider.System;
        WebhookConcurrencyGate? gate = null;

        if (webhook.ConcurrencyLimit > 0)
        {
            gate = services.GetRequiredKeyedService<WebhookConcurrencyGate>(bot.Name);

            if (!gate.TryEnter())
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                SetRetryAfter(context, webhook);
                return;
            }
        }

        CancellationTokenSource? timeout = null;
        CancellationTokenSource? linked = null;

        try
        {
            if (webhook.HandlerTimeout is { } handlerTimeout)
            {
                timeout = new CancellationTokenSource(handlerTimeout, timeProvider);
                linked = CancellationTokenSource.CreateLinkedTokenSource(lifetime.ApplicationStopping, timeout.Token);
            }

            var ct = linked?.Token ?? lifetime.ApplicationStopping;
            var result = await dispatcher.DispatchAsync(botId, update, ct);

            context.Response.StatusCode = result switch
            {
                DispatchResult.Deferred => StatusCodes.Status409Conflict,
                DispatchResult.Failed => StatusCodes.Status500InternalServerError,
                _ => StatusCodes.Status200OK
            };

            if (result is DispatchResult.Deferred or DispatchResult.Failed)
            {
                SetRetryAfter(context, webhook);
            }
        }
        catch (OperationCanceledException) when (
            timeout is { IsCancellationRequested: true } &&
            !lifetime.ApplicationStopping.IsCancellationRequested)
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            SetRetryAfter(context, webhook);
        }
        finally
        {
            linked?.Dispose();
            timeout?.Dispose();
            gate?.Exit();
        }
    }

    private static void SetRetryAfter(HttpContext context, WebhookOptions webhook)
    {
        if (webhook.RetryAfterSeconds <= 0)
        {
            return;
        }

        context.Response.Headers.RetryAfter = webhook.RetryAfterSeconds.ToString(CultureInfo.InvariantCulture);
    }

    private static bool TryResolveBot(HttpContext context, [NotNullWhen(true)] out BotOptions? bot)
    {
        bot = null;

        var routeValue = context.Request.RouteValues["botId"]?.ToString();

        if (!long.TryParse(routeValue, NumberStyles.None, CultureInfo.InvariantCulture, out var value) || value <= 0)
        {
            return false;
        }

        var registry = context.RequestServices.GetRequiredService<IBotRegistry>();

        if (!registry.TryFindById(new BotId(value), out var descriptor))
        {
            return false;
        }

        if (descriptor.Transport is not BotTransport.Webhook)
        {
            return false;
        }

        var options = context.RequestServices.GetRequiredService<TriviumOptions>();

        foreach (var candidate in options.Bots)
        {
            if (!string.Equals(candidate.Name, descriptor.Name, StringComparison.Ordinal))
            {
                continue;
            }

            bot = candidate;

            return true;
        }

        return false;
    }

    private static bool HasValidSecret(
        HttpContext context,
        BotOptions bot,
        WebhookOptions webhook,
        ILogger logger)
    {
        var expected = webhook.Secret;

        if (expected is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            LogSecretRejected(logger, bot.BotId?.Value ?? 0, GetRemoteIp(context), "not-configured");

            return false;
        }

        var provided = context.Request.Headers[SecretHeader].ToString();

        if (string.IsNullOrEmpty(provided))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            LogSecretRejected(logger, bot.BotId?.Value ?? 0, GetRemoteIp(context), "missing");

            return false;
        }

        var providedBytes = Encoding.UTF8.GetBytes(provided);

        if (CryptographicOperations.FixedTimeEquals(providedBytes, Encoding.UTF8.GetBytes(expected)))
        {
            return true;
        }

        if (webhook.PreviousSecret is { } previousSecret &&
            IsWithinRotationWindow(context, webhook) &&
            CryptographicOperations.FixedTimeEquals(providedBytes, Encoding.UTF8.GetBytes(previousSecret)))
        {
            var remoteIp = GetRemoteIp(context);

            LogPreviousSecretAccepted(logger, bot.BotId?.Value ?? 0, remoteIp);

            return true;
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        LogSecretRejected(logger, bot.BotId?.Value ?? 0, GetRemoteIp(context), "mismatch");

        return false;
    }

    private static bool IsWithinRotationWindow(HttpContext context, WebhookOptions webhook)
    {
        if (webhook.PreviousSecretExpiresAt is not { } expiresAt)
        {
            return false;
        }

        var timeProvider = context.RequestServices.GetService<TimeProvider>() ?? TimeProvider.System;

        return timeProvider.GetUtcNow() < expiresAt;
    }

    private static bool IsAllowedAddress(
        HttpContext context,
        BotOptions bot,
        WebhookOptions webhook,
        ILogger logger)
    {
        if (webhook.AllowedNetworks.Count == 0)
        {
            return true;
        }

        var remote = context.Connection.RemoteIpAddress;

        if (remote is not null)
        {
            if (remote.IsIPv4MappedToIPv6)
            {
                remote = remote.MapToIPv4();
            }

            if (webhook.AllowedNetworks.Any(network => network.Contains(remote)))
            {
                return true;
            }
        }

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        LogAddressRejected(logger, bot.BotId?.Value ?? 0, GetRemoteIp(context));

        return false;
    }

    private static string GetRemoteIp(HttpContext context)
    {
        return context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "WebhookSecretRejected",
        Level = LogLevel.Warning,
        Message = "Rejected a webhook request for bot {BotId} from {RemoteIp}: {Reason}. The provided secret is never logged.")]
    private static partial void LogSecretRejected(ILogger logger, long botId, string remoteIp, string reason);

    [LoggerMessage(
        EventId = 2,
        EventName = "WebhookPreviousSecretAccepted",
        Level = LogLevel.Information,
        Message = "Accepted a webhook request for bot {BotId} from {RemoteIp} with the previous secret; " +
                  "finish the rotation before it expires.")]
    private static partial void LogPreviousSecretAccepted(ILogger logger, long botId, string remoteIp);

    [LoggerMessage(
        EventId = 3,
        EventName = "WebhookAddressRejected",
        Level = LogLevel.Warning,
        Message = "Rejected a webhook request for bot {BotId} from {RemoteIp}: " +
                  "the address is not in the configured allowlist.")]
    private static partial void LogAddressRejected(ILogger logger, long botId, string remoteIp);
}
