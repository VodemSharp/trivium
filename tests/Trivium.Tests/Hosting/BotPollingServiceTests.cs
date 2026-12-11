using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Polling;
using Trivium.Testing;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

public sealed class BotPollingServiceTests
{
    [Fact]
    public async Task StartAsync_ReceivesDispatchesAndStopsOnCancellation()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var client = new PollingFakeClient(100);
        client.Enqueue(UpdateBuilder.CreateMessage());

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client);

        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();

        // Act
        var ct = TestContext.Current.CancellationToken;

        await polling.StartAsync(ct);

        Assert.True(PollingRecordingApplication.WaitForDispatch(TimeSpan.FromSeconds(5)));

        await polling.StopAsync(ct);

        // Assert
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);

        var getUpdates = client.LastGetUpdates;

        Assert.NotNull(getUpdates);
        Assert.NotNull(getUpdates.AllowedUpdates);
        Assert.Equal(new[]
        {
            UpdateType.Message
        }, getUpdates.AllowedUpdates);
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
