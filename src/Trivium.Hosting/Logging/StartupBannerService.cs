using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Trivium.Hosting.Bots;
using Trivium.Routing;

namespace Trivium.Hosting.Logging;

/// <summary>
/// Logs a secret-free startup banner with the configured bots, their transports, the route count and the hosting
/// assembly version. Runs before the identity service and the transports.
/// </summary>
internal sealed partial class StartupBannerService(
    IBotRegistry registry,
    TriviumRouteTable table,
    ILogger<StartupBannerService> logger) : IHostedService
{
    /// <inheritdoc />
    public Task StartAsync(CancellationToken ct)
    {
        var bots = string.Join(
            ", ",
            registry.Bots.Select(static bot => $"{bot.Name} ({bot.Transport})"));

        var assembly = typeof(StartupBannerService).Assembly;
        var assemblyName = assembly.GetName();
        var version = assemblyName.Version?.ToString() ?? "unknown";

        LogBanner(logger, version, registry.Bots.Count, table.Routes.Count, bots);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "StartupBanner",
        Level = LogLevel.Information,
        Message = "Trivium {Version} starting with {BotCount} bot(s), {RouteCount} route(s). Bots: {Bots}.")]
    private static partial void LogBanner(
        ILogger logger,
        string version,
        int botCount,
        int routeCount,
        string bots);
}
