using Microsoft.Extensions.Diagnostics.HealthChecks;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
using Trivium.Identifiers;

namespace Trivium.Tests.Hosting.Health;

public sealed class BotRegistryHealthCheckTests
{
    [Fact]
    public async Task CheckHealthAsync_WithBots_IsHealthyAndListsEachTransport()
    {
        // Arrange
        var registry = new BotRegistry(
        [
            CreateDescriptor("support", BotTransport.Polling, 100),
            CreateDescriptor("shop", BotTransport.Webhook, 200)
        ]);

        var check = new BotRegistryHealthCheck(registry);

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Healthy, result.Status);
        Assert.Contains("2 bot(s)", result.Description, StringComparison.Ordinal);

        var support = Assert.IsType<Dictionary<string, object>>(result.Data["support"]);
        var shop = Assert.IsType<Dictionary<string, object>>(result.Data["shop"]);

        Assert.Equal("Polling", support["transport"]);
        Assert.Equal("Webhook", shop["transport"]);
    }

    [Fact]
    public async Task CheckHealthAsync_WithoutBots_IsUnhealthy()
    {
        // Arrange
        var check = new BotRegistryHealthCheck(new BotRegistry([]));

        // Act
        var result = await check.CheckHealthAsync(new HealthCheckContext(), TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    private static BotDescriptor CreateDescriptor(string name, BotTransport transport, long botId)
    {
        return new BotDescriptor(new BotOptions(
            name,
            transport,
            new BotId(botId),
            $"{botId}:secret",
            $"{name}_bot",
            [],
            new CommandSyncOptions(CommandSyncMode.None), null, null, 3, TimeSpan.FromSeconds(60)));
    }
}
