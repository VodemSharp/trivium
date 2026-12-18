using Microsoft.Extensions.DependencyInjection;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

public sealed class ResilienceConfigurationTests
{
    [Fact]
    public void AddTrivium_StoresTheDefaultRetry()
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
        Assert.Equal(3, bot.TooManyRequestsRetryCount);
        Assert.Equal(TimeSpan.FromSeconds(60), bot.TooManyRequestsRetryThreshold);
    }

    [Fact]
    public void AddTrivium_StoresTheConfiguredRetry()
    {
        // Arrange
        var services = new ServiceCollection();
        services.AddTrivium<HealthyApplication>(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithTooManyRequestsRetry(5, TimeSpan.FromSeconds(30))));

        using var provider = services.BuildServiceProvider();

        // Act
        var options = provider.GetRequiredService<TriviumOptions>();
        var bot = Assert.Single(options.Bots);

        // Assert
        Assert.Equal(5, bot.TooManyRequestsRetryCount);
        Assert.Equal(TimeSpan.FromSeconds(30), bot.TooManyRequestsRetryThreshold);
    }

    [Fact]
    public void WithTooManyRequestsRetry_WhenTheCountIsNegative_Throws()
    {
        // Arrange
        var builder = new BotBuilder();

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => builder.WithTooManyRequestsRetry(-1, TimeSpan.FromSeconds(1)));

        // Assert
        Assert.Equal("retryCount", exception.ParamName);
    }

    [Fact]
    public void WithTooManyRequestsRetry_WhenTheThresholdIsNegative_Throws()
    {
        // Arrange
        var builder = new BotBuilder();

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => builder.WithTooManyRequestsRetry(1, TimeSpan.FromSeconds(-1)));

        // Assert
        Assert.Equal("retryThreshold", exception.ParamName);
    }

    [Fact]
    public void WithTooManyRequestsRetry_WhenTheThresholdExceedsTheSupportedRange_Throws()
    {
        // Arrange
        var builder = new BotBuilder();

        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => builder.WithTooManyRequestsRetry(1, TimeSpan.FromSeconds((double)int.MaxValue + 1)));

        // Assert
        Assert.Equal("retryThreshold", exception.ParamName);
    }
}
