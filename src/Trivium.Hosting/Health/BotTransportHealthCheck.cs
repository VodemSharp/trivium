using System.Globalization;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;

namespace Trivium.Hosting.Health;

/// <summary>
/// Reports the live state of every polling bot: whether its loop is running, its consecutive polling failures and the
/// last success and failure timestamps. Webhook and disabled bots are listed without contributing to the status.
/// </summary>
internal sealed class BotTransportHealthCheck(IBotRegistry registry, BotHealthTracker tracker) : IHealthCheck
{
    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var snapshots = tracker.Snapshot();
        var data = new Dictionary<string, object>(StringComparer.Ordinal);
        var pollingBots = 0;
        var unhealthy = 0;
        var degraded = 0;

        foreach (var bot in registry.Bots)
        {
            if (bot.Transport is BotTransport.None or BotTransport.Webhook)
            {
                data[bot.Name] = new Dictionary<string, object>(StringComparer.Ordinal)
                {
                    ["transport"] = bot.Transport.ToString(),
                    ["monitored"] = false
                };

                continue;
            }

            pollingBots++;

            var state = snapshots.GetValueOrDefault(bot.Name);

            data[bot.Name] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["running"] = state.IsRunning,
                ["consecutiveFailures"] = state.ConsecutiveFailures,
                ["lastSuccessAt"] = state.LastSuccessAt?.ToString("O", CultureInfo.InvariantCulture) ?? "never",
                ["lastFailureAt"] = state.LastFailureAt?.ToString("O", CultureInfo.InvariantCulture) ?? "never",
                ["lastError"] = state.LastError ?? string.Empty
            };

            if (!state.IsRunning)
            {
                unhealthy++;
            }
            else if (state.ConsecutiveFailures > 0)
            {
                degraded++;
            }
        }

        if (unhealthy > 0)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy(
                $"{unhealthy} of {pollingBots} polling bot(s) are not running.",
                data: data));
        }

        if (degraded > 0)
        {
            return Task.FromResult(HealthCheckResult.Degraded(
                $"{degraded} of {pollingBots} polling bot(s) reported transient failures.",
                data: data));
        }

        var description = pollingBots == 0
            ? "No polling bots are configured."
            : $"{pollingBots} polling bot(s) are running.";

        return Task.FromResult(HealthCheckResult.Healthy(description, data: data));
    }
}
