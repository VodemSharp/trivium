using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Trivium.Hosting.Configuration;

namespace Trivium.Hosting.Health;

/// <summary>
/// Reports the Telegram webhook status of every bot that manages its webhook: whether a webhook is registered, the
/// pending update count, the last delivery error and the connection limit. The secret and the webhook URL are never
/// included; a failed query is reported with a sanitized exception classification.
/// </summary>
internal sealed class BotWebhookHealthCheck(TriviumOptions options, IServiceProvider provider) : IHealthCheck
{
    /// <inheritdoc />
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var data = new Dictionary<string, object>(StringComparer.Ordinal);
        var managed = 0;
        var failed = 0;
        var degraded = 0;

        foreach (var bot in options.Bots)
        {
            if (bot.Transport is not BotTransport.Webhook ||
                bot.BotId is null ||
                bot.WebhookManagement is null)
            {
                continue;
            }

            managed++;

            try
            {
                var client = provider.GetRequiredKeyedService<ITelegramBotClient>(bot.Name);
                var info = await client.GetWebhookInfo(ct);
                var registered = !string.IsNullOrEmpty(info.Url);

                data[bot.Name] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["registered"] = registered,
                    ["pendingUpdates"] = info.PendingUpdateCount,
                    ["maxConnections"] = info.MaxConnections?.ToString(CultureInfo.InvariantCulture) ?? "default",
                    ["lastErrorAt"] = info.LastErrorDate?.ToString("O", CultureInfo.InvariantCulture) ?? "never",
                    ["lastError"] = info.LastErrorMessage ?? string.Empty
                };

                if (!registered || info.LastErrorDate is not null)
                {
                    degraded++;
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                failed++;

                data[bot.Name] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["error"] = DescribeFailure(exception)
                };
            }
        }

        if (managed == 0)
        {
            return HealthCheckResult.Healthy("No managed webhook bots are configured.", data: data);
        }

        if (failed > 0)
        {
            return HealthCheckResult.Unhealthy(
                $"{failed} of {managed} managed webhook bot(s) could not be queried.",
                data: data);
        }

        if (degraded > 0)
        {
            return HealthCheckResult.Degraded(
                $"{degraded} of {managed} managed webhook bot(s) are not registered or have reported delivery errors.",
                data: data);
        }

        return HealthCheckResult.Healthy(
            $"{managed} managed webhook bot(s) are registered without delivery errors.",
            data: data);
    }

    private static string DescribeFailure(Exception exception)
    {
        if (exception is ApiRequestException apiRequest)
        {
            return $"ApiRequestException {apiRequest.ErrorCode}";
        }

        var type = exception.GetType();

        return type.Name;
    }
}
