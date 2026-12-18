using Microsoft.Extensions.Diagnostics.HealthChecks;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
using Trivium.Identifiers;

namespace Trivium.Tests.Hosting.Health;

public sealed class BotTransportHealthCheckTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task CheckHealthAsync_WhenAPollingBotRuns_IsHealthy()
    {
        // Arrange
        var tracker = new BotHealthTracker();
        tracker.Started("support");
        tracker.Succeeded("support", _now);

        var check = CreateCheck([CreateDescriptor("support", BotTransport.Polling)], tracker);

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Healthy, result.Status);

        var support = Assert.IsType<Dictionary<string, object>>(result.Data["support"]);

        Assert.True(support["running"] is true);
        Assert.Equal(_now.ToString("O", System.Globalization.CultureInfo.InvariantCulture), support["lastSuccessAt"]);
    }

    [Fact]
    public async Task CheckHealthAsync_WhenAPollingBotHasFailures_IsDegraded()
    {
        // Arrange
        var tracker = new BotHealthTracker();
        tracker.Started("support");
        tracker.Failed("support", _now, "boom");

        var check = CreateCheck([CreateDescriptor("support", BotTransport.Polling)], tracker);

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Degraded, result.Status);

        var support = Assert.IsType<Dictionary<string, object>>(result.Data["support"]);

        Assert.Equal(1, support["consecutiveFailures"]);
        Assert.Equal("boom", support["lastError"]);
    }

    [Fact]
    public async Task CheckHealthAsync_WhenAPollingBotIsNotRunning_IsUnhealthy()
    {
        // Arrange
        var tracker = new BotHealthTracker();
        var check = CreateCheck([CreateDescriptor("support", BotTransport.Polling)], tracker);

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Contains("not running", result.Description, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CheckHealthAsync_WhenOnlyNonPollingBotsExist_IsHealthyAndListsThem()
    {
        // Arrange
        var tracker = new BotHealthTracker();
        var check = CreateCheck(
        [
            CreateDescriptor("web", BotTransport.Webhook),
            CreateDescriptor("off", BotTransport.None)
        ], tracker);

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Healthy, result.Status);
        Assert.Contains("No polling bots", result.Description, StringComparison.Ordinal);

        var web = Assert.IsType<Dictionary<string, object>>(result.Data["web"]);
        var off = Assert.IsType<Dictionary<string, object>>(result.Data["off"]);

        Assert.Equal("Webhook", web["transport"]);
        Assert.Equal("None", off["transport"]);
        Assert.False(Assert.IsType<bool>(web["monitored"]));
    }

    private static BotTransportHealthCheck CreateCheck(BotDescriptor[] descriptors, BotHealthTracker tracker)
    {
        return new BotTransportHealthCheck(new BotRegistry(descriptors), tracker);
    }

    private static BotDescriptor CreateDescriptor(string name, BotTransport transport)
    {
        BotId? botId = transport is BotTransport.None ? null : new BotId(100);

        return new BotDescriptor(new BotOptions(
            name,
            transport,
            botId,
            botId is { } id ? $"{id.Value}:secret" : null,
            $"{name}_bot",
            [],
            new CommandSyncOptions(CommandSyncMode.None), null, null, 3, TimeSpan.FromSeconds(60)));
    }
}
