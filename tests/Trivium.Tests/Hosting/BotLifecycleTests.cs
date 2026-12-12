using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Telegram.Bot;
using Trivium.Exceptions;
using Trivium.Hosting;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;
using Trivium.Testing;
using Trivium.Tests.Fixtures;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

[Collection(PollingFixture.Name)]
public sealed class BotLifecycleTests
{
    [Fact]
    public async Task StartAsync_StartsOnlyTheRequestedBot()
    {
        // Arrange
        TwoBotApplication.Reset();

        var support = new PollingFakeClient(100);
        var shop = new PollingFakeClient(200);

        await using var provider = CreateTwoBotProvider(support, shop);
        var lifecycle = provider.GetRequiredService<IBotLifecycle>();
        var ct = TestContext.Current.CancellationToken;

        Assert.False(lifecycle.IsRunning("support"));
        Assert.False(lifecycle.IsRunning("shop"));

        // Act
        await lifecycle.StartAsync("support", ct);
        support.Enqueue(UpdateBuilder.CreateMessage("/support"));

        // Assert
        Assert.True(TwoBotApplication.WaitForSupportOnly(TimeSpan.FromSeconds(5)));
        Assert.True(lifecycle.IsRunning("support"));
        Assert.False(lifecycle.IsRunning("shop"));
        Assert.Equal(0, shop.GetUpdatesCount);

        await lifecycle.StartAsync("shop", ct);
        shop.Enqueue(UpdateBuilder.CreateMessage("/shop"));

        Assert.True(TwoBotApplication.WaitForShopOnly(TimeSpan.FromSeconds(5)));
        Assert.True(lifecycle.IsRunning("shop"));

        await lifecycle.StopAsync("support", ct);
        await lifecycle.StopAsync("shop", ct);
    }

    [Fact]
    public async Task RestartAsync_StopsAndStartsTheSameBot()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var client = new PollingFakeClient(100);

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client);

        var lifecycle = provider.GetRequiredService<IBotLifecycle>();
        var ct = TestContext.Current.CancellationToken;

        await lifecycle.StartAsync("main", ct);
        client.Enqueue(UpdateBuilder.CreateMessage());

        Assert.True(PollingRecordingApplication.WaitForDispatch(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);

        PollingRecordingApplication.Reset();

        // Act
        await lifecycle.RestartAsync("main", ct);
        client.Enqueue(UpdateBuilder.CreateMessage());

        // Assert
        Assert.True(PollingRecordingApplication.WaitForDispatch(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);
        Assert.True(lifecycle.IsRunning("main"));

        await lifecycle.StopAsync("main", ct);

        Assert.False(lifecycle.IsRunning("main"));
    }

    [Fact]
    public async Task StartAsync_WhenTheBotIsNotRegistered_Throws()
    {
        // Arrange
        var client = new PollingFakeClient(100);

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot.UsePolling().WithToken("100:secret")),
            client);

        var lifecycle = provider.GetRequiredService<IBotLifecycle>();

        // Act
        var exception = await Assert.ThrowsAsync<TriviumConfigurationException>(
            async () => await lifecycle.StartAsync("missing", TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("missing", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task StartAsync_WhenTheBotHasNoPollingTransport_Throws()
    {
        // Arrange
        var client = new PollingFakeClient(100);

        await using var provider = CreateProvider(
            builder => builder
                .AddBot("main", bot => bot.UsePolling().WithToken("100:secret"))
                .AddBot("off", bot => bot.UseNone()),
            client);

        var lifecycle = provider.GetRequiredService<IBotLifecycle>();

        // Act
        var exception = await Assert.ThrowsAsync<TriviumConfigurationException>(
            async () => await lifecycle.StartAsync("off", TestContext.Current.CancellationToken));

        // Assert
        Assert.Contains("off", exception.Message, StringComparison.Ordinal);
    }

    private static ServiceProvider CreateTwoBotProvider(PollingFakeClient support, PollingFakeClient shop)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<TwoBotApplication>(builder =>
        {
            builder.AddBot(
                "support",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("support_bot"));

            builder.AddBot(
                "shop",
                bot => bot
                    .UsePolling()
                    .WithToken("200:secret")
                    .WithUsername("shop_bot"));
        });

        services.Replace(ServiceDescriptor.KeyedSingleton<ITelegramBotClient>("support", support));
        services.Replace(ServiceDescriptor.KeyedSingleton<ITelegramBotClient>("shop", shop));

        return services.BuildServiceProvider();
    }

    private static ServiceProvider CreateProvider(
        Action<TriviumBuilder> configure,
        ITelegramBotClient client)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<PollingRecordingApplication>(configure);
        services.Replace(ServiceDescriptor.KeyedSingleton("main", client));

        return services.BuildServiceProvider();
    }
}
