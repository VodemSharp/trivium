using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using Trivium.Hosting;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Logging;
using Trivium.Hosting.Polling;
using Trivium.Testing;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

public sealed class PollingRegistrationTests
{
    [Fact]
    public void AddTrivium_WhenTheBotUsesPolling_RegistersBannerThenIdentityThenPolling()
    {
        // Arrange
        using var provider = CreateProvider(bot => bot.UsePolling().WithToken("100:secret"));

        // Act
        var hosted = provider.GetServices<IHostedService>().ToArray();

        // Assert
        Assert.IsType<StartupBannerService>(hosted[0]);
        Assert.IsType<BotIdentityService>(hosted[1]);
        Assert.IsType<BotPollingService>(hosted[2]);
    }

    [Fact]
    public void AddTrivium_WhenTheBotIsDisabled_DoesNotRegisterPolling()
    {
        // Arrange
        using var provider = CreateProvider(bot => bot.UseNone());

        // Act
        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>();

        // Assert
        Assert.Empty(polling);
    }

    [Fact]
    public void AddTrivium_WhenTheBotUsesWebhook_DoesNotRegisterPolling()
    {
        // Arrange
        using var provider = CreateProvider(bot => bot.UseWebhook().WithToken("100:secret"));

        // Act
        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>();

        // Assert
        Assert.Empty(polling);
    }

    private static ServiceProvider CreateProvider(Action<BotBuilder> configureBot)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<HealthyApplication>(builder => builder.AddBot("main", configureBot));
        services.Replace(ServiceDescriptor.KeyedSingleton<ITelegramBotClient>("main", new FakeTelegramBotClient(100)));

        return services.BuildServiceProvider();
    }
}
