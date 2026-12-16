using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Trivium.Hosting.Health;

/// <summary>Registers the Trivium health checks with the application's health-check service.</summary>
public static class TriviumHealthCheckExtensions
{
    // ReSharper disable once UnusedMethodReturnValue.Global
    /// <summary>
    /// Adds the bot-registry, per-bot transport and managed-webhook health checks. Call it after <c>AddTrivium</c>; the
    /// checks report under the <c>trivium</c> and <c>ready</c> tags.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The health-checks builder so further checks can be added.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> is <see langword="null"/>.</exception>
    public static IHealthChecksBuilder AddTriviumHealthChecks(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<BotHealthTracker>();

        var builder = services.AddHealthChecks();

        builder.AddCheck<BotRegistryHealthCheck>(
            "trivium-bot-registry",
            tags: ["trivium", "ready"]);

        builder.AddCheck<BotTransportHealthCheck>(
            "trivium-bot-transports",
            tags: ["trivium", "ready"]);

        builder.AddCheck<BotWebhookHealthCheck>(
            "trivium-bot-webhooks",
            tags: ["trivium", "ready"]);

        return builder;
    }
}
