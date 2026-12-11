using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using Trivium.Hosting;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Commands;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Logging;
using Trivium.Hosting.Polling;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

public sealed class CommandSyncRegistrationTests
{
    [Fact]
    public void AddTrivium_WhenCommandSyncIsEnabled_RegistersBannerThenIdentityThenCommandSyncThenPolling()
    {
        // Arrange
        using var provider = CreateProvider(bot => bot
            .UsePolling()
            .WithToken("100:secret")
            .WithCommandSync(CommandSyncMode.Replace));

        // Act
        var hosted = provider.GetServices<IHostedService>().ToArray();

        // Assert
        Assert.Collection(
            hosted,
            static service => Assert.IsType<StartupBannerService>(service),
            static service => Assert.IsType<BotIdentityService>(service),
            static service => Assert.IsType<BotCommandSyncService>(service),
            static service => Assert.IsType<BotPollingService>(service));
    }

    [Fact]
    public void AddTrivium_WhenCommandSyncIsNone_DoesNotRegisterCommandSync()
    {
        // Arrange
        using var provider = CreateProvider(bot => bot.UsePolling().WithToken("100:secret"));

        // Act
        var sync = provider.GetServices<IHostedService>().OfType<BotCommandSyncService>();

        // Assert
        Assert.Empty(sync);
    }

    [Fact]
    public void AddTrivium_WhenOnlyADisabledBotSyncs_DoesNotRegisterCommandSync()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<CommandSyncApplication>(builder => builder.AddBot(
            "support",
            bot => bot.UseNone().WithCommandSync(CommandSyncMode.Replace)));

        using var provider = services.BuildServiceProvider();

        // Act
        var sync = provider.GetServices<IHostedService>().OfType<BotCommandSyncService>();

        // Assert
        Assert.Empty(sync);
    }

    private static ServiceProvider CreateProvider(Action<BotBuilder> configureBot)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<CommandSyncApplication>(builder => builder.AddBot("support", configureBot));
        services.Replace(
            ServiceDescriptor.KeyedSingleton<ITelegramBotClient>("support", new CommandSyncFakeClient(100)));

        return services.BuildServiceProvider();
    }
}
