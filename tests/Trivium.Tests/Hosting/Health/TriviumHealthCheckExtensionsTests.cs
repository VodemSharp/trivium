using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Trivium.Hosting;
using Trivium.Hosting.Health;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting.Health;

public sealed class TriviumHealthCheckExtensionsTests
{
    [Fact]
    public void AddTriviumHealthChecks_RegistersTheRegistryAndTransportChecks()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<HealthyApplication>(builder => builder.AddBot("main", bot => bot.UseNone()));
        var healthChecks = services.AddTriviumHealthChecks();

        using var provider = services.BuildServiceProvider();
        var optionsAccessor = provider.GetRequiredService<IOptions<HealthCheckServiceOptions>>();
        var options = optionsAccessor.Value;

        // Act
        var trivium = options.Registrations
            .Where(static registration => registration.Name.StartsWith("trivium-", StringComparison.Ordinal))
            .ToArray();

        // Assert
        Assert.Same(services, healthChecks.Services);
        Assert.Equal(
            ["trivium-bot-registry", "trivium-bot-transports", "trivium-bot-webhooks"],
            trivium.Select(static registration => registration.Name));

        Assert.All(trivium, static registration => Assert.Contains("ready", registration.Tags));
    }

    [Fact]
    public async Task AddTriviumHealthChecks_WhenNoPollingBotsExist_ReportsHealthy()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<HealthyApplication>(builder => builder.AddBot("main", bot => bot.UseNone()));
        services.AddTriviumHealthChecks();

        await using var provider = services.BuildServiceProvider();
        var health = provider.GetRequiredService<HealthCheckService>();

        // Act
        var report = await health.CheckHealthAsync(TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(HealthStatus.Healthy, report.Status);
        Assert.Contains("trivium-bot-registry", report.Entries.Keys);
        Assert.Contains("trivium-bot-transports", report.Entries.Keys);
        Assert.Contains("trivium-bot-webhooks", report.Entries.Keys);
    }
}
