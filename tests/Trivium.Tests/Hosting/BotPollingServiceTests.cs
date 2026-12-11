using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types.Enums;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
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

    [Fact]
    public async Task StartAsync_WhenAnUpdateIsDispatched_RecordsTransportHealth()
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
        var tracker = provider.GetRequiredService<BotHealthTracker>();
        var ct = TestContext.Current.CancellationToken;

        // Act
        await polling.StartAsync(ct);

        Assert.True(PollingRecordingApplication.WaitForDispatch(TimeSpan.FromSeconds(5)));

        for (var attempt = 0; attempt < 100; attempt++)
        {
            var current = tracker.Get("main");

            if (current.LastSuccessAt is not null)
            {
                break;
            }

            await Task.Delay(50, ct);
        }

        var running = tracker.Get("main");

        await polling.StopAsync(ct);

        var stopped = tracker.Get("main");

        // Assert
        Assert.True(running.IsRunning);
        Assert.NotNull(running.LastSuccessAt);
        Assert.False(stopped.IsRunning);
    }

    [Fact]
    public async Task StartAsync_WhenPollingFails_RecordsTheFailure()
    {
        // Arrange
        var client = new PollingFakeClient(100);
        client.FailNext(new ApiRequestException("boom", 500));

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client);

        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var tracker = provider.GetRequiredService<BotHealthTracker>();
        var ct = TestContext.Current.CancellationToken;

        // Act
        await polling.StartAsync(ct);

        for (var attempt = 0; attempt < 100; attempt++)
        {
            var current = tracker.Get("main");

            if (current.ConsecutiveFailures > 0)
            {
                break;
            }

            await Task.Delay(50, ct);
        }

        var state = tracker.Get("main");

        await polling.StopAsync(ct);

        // Assert
        Assert.Equal(1, state.ConsecutiveFailures);
        Assert.Equal("ApiRequestException 500", state.LastError);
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
