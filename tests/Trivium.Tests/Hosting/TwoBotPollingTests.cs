using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using Trivium.Hosting;
using Trivium.Hosting.Polling;
using Trivium.Testing;
using Trivium.Tests.Fixtures;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

[Collection(PollingFixture.Name)]
public sealed class TwoBotPollingTests
{
    [Fact]
    public async Task StartAsync_BothBots_DispatchConcurrentlyAndIsolateRoutes()
    {
        // Arrange
        TwoBotApplication.Reset();

        var support = new PollingFakeClient(100);
        var shop = new PollingFakeClient(200);

        support.Enqueue(UpdateBuilder.CreateMessage("/global"));
        shop.Enqueue(UpdateBuilder.CreateMessage("/global"));

        await using var provider = CreateProvider(support, shop);
        var services = provider.GetServices<IHostedService>().OfType<BotPollingService>().ToArray();
        var ct = TestContext.Current.CancellationToken;

        // Act
        foreach (var service in services)
        {
            await service.StartAsync(ct);
        }

        Assert.True(TwoBotApplication.WaitForGlobal(TimeSpan.FromSeconds(5)));
        Assert.Equal(2, TwoBotApplication.GlobalCount);

        support.Enqueue(UpdateBuilder.CreateMessage("/support"));
        shop.Enqueue(UpdateBuilder.CreateMessage("/support"));
        support.Enqueue(UpdateBuilder.CreateMessage("/shop"));
        shop.Enqueue(UpdateBuilder.CreateMessage("/shop"));

        // Assert
        Assert.True(TwoBotApplication.WaitForSupportOnly(TimeSpan.FromSeconds(5)));
        Assert.True(TwoBotApplication.WaitForShopOnly(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, TwoBotApplication.SupportOnlyCount);
        Assert.Equal(1, TwoBotApplication.ShopOnlyCount);

        foreach (var service in services)
        {
            await service.StopAsync(ct);
        }
    }

    [Fact]
    public async Task StopAsync_WhenOneBotStops_TheOtherKeepsPolling()
    {
        // Arrange
        TwoBotApplication.Reset();

        var support = new PollingFakeClient(100);
        var shop = new PollingFakeClient(200);

        support.Enqueue(UpdateBuilder.CreateMessage("/global"));
        shop.Enqueue(UpdateBuilder.CreateMessage("/global"));

        await using var provider = CreateProvider(support, shop);
        var services = provider.GetServices<IHostedService>().OfType<BotPollingService>().ToArray();
        var supportService = services.Single(
            service => string.Equals(service.BotName, "support", StringComparison.Ordinal));

        var shopService = services.Single(
            service => string.Equals(service.BotName, "shop", StringComparison.Ordinal));

        var ct = TestContext.Current.CancellationToken;

        // Act
        await supportService.StartAsync(ct);
        await shopService.StartAsync(ct);

        Assert.True(TwoBotApplication.WaitForGlobal(TimeSpan.FromSeconds(5)));

        await supportService.StopAsync(ct);

        shop.Enqueue(UpdateBuilder.CreateMessage("/shop"));

        // Assert
        Assert.True(TwoBotApplication.WaitForShopOnly(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, TwoBotApplication.ShopOnlyCount);
        Assert.Equal(0, TwoBotApplication.SupportOnlyCount);

        await shopService.StopAsync(ct);
    }

    private static ServiceProvider CreateProvider(PollingFakeClient support, PollingFakeClient shop)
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
}
