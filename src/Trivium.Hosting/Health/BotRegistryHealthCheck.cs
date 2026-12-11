using Microsoft.Extensions.Diagnostics.HealthChecks;
using Trivium.Hosting.Bots;

namespace Trivium.Hosting.Health;

/// <summary>Reports the configured bot registry and the transport of each bot.</summary>
internal sealed class BotRegistryHealthCheck(IBotRegistry registry) : IHealthCheck
{
    /// <inheritdoc />
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var bots = registry.Bots;

        if (bots.Count == 0)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("No bots are configured."));
        }

        var data = new Dictionary<string, object>(bots.Count, StringComparer.Ordinal);

        foreach (var bot in bots)
        {
            data[bot.Name] = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                ["transport"] = bot.Transport.ToString()
            };
        }

        return Task.FromResult(HealthCheckResult.Healthy(
            $"{bots.Count} bot(s) configured.",
            data: data));
    }
}
