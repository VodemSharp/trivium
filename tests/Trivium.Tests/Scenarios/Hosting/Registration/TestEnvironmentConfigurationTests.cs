using Microsoft.Extensions.DependencyInjection;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;

namespace Trivium.Tests.Scenarios.Hosting.Registration;

public sealed class TestEnvironmentConfigurationTests
{
    [Fact]
    public void AddTrivium_DefaultsToTheProductionEnvironment()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddTrivium<HealthyApplication>(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")));

        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<TriviumOptions>();
        var bot = Assert.Single(options.Bots);

        // Assert
        Assert.False(bot.UseTestEnvironment);
    }

    [Fact]
    public void AddTrivium_WhenUseTestEnvironmentIsCalled_StoresTheFlag()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddTrivium<HealthyApplication>(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .UseTestEnvironment()
                    .WithToken("100:secret")));

        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<TriviumOptions>();
        var bot = Assert.Single(options.Bots);

        // Assert
        Assert.True(bot.UseTestEnvironment);
    }
}
