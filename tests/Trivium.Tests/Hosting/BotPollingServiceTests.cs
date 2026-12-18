using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Deduplication;
using Trivium.Dispatch;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Health;
using Trivium.Hosting.Polling;
using Trivium.Identifiers;
using Trivium.Testing;
using Trivium.Tests.Fixtures;
using Trivium.Tests.Hosting.TestApplications;

namespace Trivium.Tests.Hosting;

[Collection(PollingFixture.Name)]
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
    public async Task StartAsync_WhenAnUnknownUpdateArrives_AdvancesTheOffsetAndContinues()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var client = new PollingFakeClient(100);
        client.Enqueue(
            UpdateBuilder.CreateUnknown(updateId: 5),
            UpdateBuilder.CreateMessage(updateId: 6));

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client);

        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var ct = TestContext.Current.CancellationToken;

        // Act
        await polling.StartAsync(ct);

        Assert.True(PollingRecordingApplication.WaitForDispatch(TimeSpan.FromSeconds(5)));
        await WaitForGetUpdatesAsync(client, 2, ct);

        // Assert
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);
        Assert.Equal(7, client.LastGetUpdates?.Offset);

        await polling.StopAsync(ct);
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
        var lifetime = new RecordingApplicationLifetime();
        client.FailNext(new ApiRequestException("boom", 500));

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client,
            services => services.AddSingleton<IHostApplicationLifetime>(lifetime));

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
        Assert.Equal(0, lifetime.StopCount);
    }

    [Fact]
    public async Task StartAsync_WhenPollingFailsFatally_ReportsStoppedAndRequestsHostShutdown()
    {
        // Arrange
        var client = new PollingFakeClient(100);
        var lifetime = new RecordingApplicationLifetime();
        client.FailFatal();

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client,
            services => services.AddSingleton<IHostApplicationLifetime>(lifetime));

        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var tracker = provider.GetRequiredService<BotHealthTracker>();
        var ct = TestContext.Current.CancellationToken;

        // Act
        await polling.StartAsync(ct);
        await lifetime.StopRequested.WaitAsync(TimeSpan.FromSeconds(5), ct);

        var state = tracker.Get("main");

        await polling.StopAsync(ct);

        // Assert
        Assert.Equal(1, lifetime.StopCount);
        Assert.False(state.IsRunning);
        Assert.Equal(1, state.ConsecutiveFailures);
    }

    [Fact]
    public async Task StartAsync_WhileAnUpdateIsInFlight_DoesNotPollAgain()
    {
        // Arrange
        DrainApplication.Reset();

        var client = new PollingFakeClient(100);
        client.Enqueue(UpdateBuilder.CreateMessage("/block"));

        await using var provider = CreateDrainProvider(client, static _ => { });
        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var ct = TestContext.Current.CancellationToken;

        await polling.StartAsync(ct);

        Assert.True(DrainApplication.WaitForStart(TimeSpan.FromSeconds(5)));

        // Act
        await Task.Delay(200, ct);

        var pollsWhileBlocked = client.GetUpdatesCount;

        DrainApplication.Release();
        await polling.StopAsync(ct);

        // Assert
        Assert.Equal(1, pollsWhileBlocked);
    }

    [Fact]
    public async Task StopAsync_WhenAnUpdateIsInFlight_WaitsForItToFinish()
    {
        // Arrange
        DrainApplication.Reset();

        var client = new PollingFakeClient(100);
        client.Enqueue(UpdateBuilder.CreateMessage("/block"));

        await using var provider = CreateDrainProvider(client, static _ => { });
        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var ct = TestContext.Current.CancellationToken;

        await polling.StartAsync(ct);

        Assert.True(DrainApplication.WaitForStart(TimeSpan.FromSeconds(5)));

        // Act
        var stop = polling.StopAsync(ct);

        await Task.Delay(100, ct);

        var completedEarly = stop.IsCompleted;

        DrainApplication.Release();
        await stop.WaitAsync(TimeSpan.FromSeconds(5), ct);

        // Assert
        Assert.False(completedEarly);
    }

    [Fact]
    public async Task StopAsync_WhenTheDrainTimeoutExpires_CancelsTheInFlightUpdate()
    {
        // Arrange
        DrainApplication.Reset();

        var client = new PollingFakeClient(100);
        client.Enqueue(UpdateBuilder.CreateMessage("/block"));

        await using var provider = CreateDrainProvider(
            client,
            static services => services.Configure<HostOptions>(
                static options => options.ShutdownTimeout = TimeSpan.FromMilliseconds(100)));

        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var ct = TestContext.Current.CancellationToken;

        await polling.StartAsync(ct);

        Assert.True(DrainApplication.WaitForStart(TimeSpan.FromSeconds(5)));

        // Act
        var stop = polling.StopAsync(ct);

        await stop.WaitAsync(TimeSpan.FromSeconds(5), ct);

        // Assert
        Assert.True(stop.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task StartAsync_WhenAnIngressFilterAcknowledges_AdvancesTheOffset()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var client = new PollingFakeClient(100);
        client.Enqueue(UpdateBuilder.CreateMessage(updateId: 5));

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client,
            services => services.AddSingleton<IUpdateIngress>(
                new UpdateIngress([new DelegateIngressFilter((_, _, _) => IngressOutcome.Acknowledge)])));

        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var ct = TestContext.Current.CancellationToken;

        // Act
        await polling.StartAsync(ct);
        await WaitForGetUpdatesAsync(client, 2, ct);

        // Assert
        Assert.Equal(6, client.LastGetUpdates?.Offset);
        Assert.Equal(0, PollingRecordingApplication.InvokedCount);

        await polling.StopAsync(ct);
    }

    [Fact]
    public async Task StartAsync_WhenAnIngressFilterDefers_HoldsTheOffsetAndRereads()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var client = new PollingFakeClient(100);
        client.Enqueue(UpdateBuilder.CreateMessage(updateId: 5));
        client.Enqueue(UpdateBuilder.CreateMessage(updateId: 5));

        var calls = 0;

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client,
            services => services.AddSingleton<IUpdateIngress>(
                new UpdateIngress([
                    new DelegateIngressFilter((_, _, _) => Interlocked.Increment(ref calls) == 1
                        ? IngressOutcome.Defer
                        : IngressOutcome.Continue)
                ])));

        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var ct = TestContext.Current.CancellationToken;

        // Act
        await polling.StartAsync(ct);

        Assert.True(PollingRecordingApplication.WaitForDispatch(TimeSpan.FromSeconds(5)));
        await WaitForGetUpdatesAsync(client, 3, ct);

        // Assert
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);
        Assert.Contains(5, client.GetUpdatesOffsets);
        Assert.Contains(6, client.GetUpdatesOffsets);

        await polling.StopAsync(ct);
    }

    [Fact]
    public async Task StartAsync_WhenTheDeduplicationBackendFails_DispatchesTheUpdate()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var client = new PollingFakeClient(100);
        client.Enqueue(UpdateBuilder.CreateMessage(updateId: 5));

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client,
            services => services.AddDeduplication<FailingDeduplicator>());

        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var ct = TestContext.Current.CancellationToken;

        // Act
        await polling.StartAsync(ct);

        Assert.True(PollingRecordingApplication.WaitForDispatch(TimeSpan.FromSeconds(5)));
        await WaitForGetUpdatesAsync(client, 2, ct);

        // Assert
        Assert.Equal(1, PollingRecordingApplication.InvokedCount);
        Assert.Equal(6, client.LastGetUpdates?.Offset);

        await polling.StopAsync(ct);
    }

    [Fact]
    public async Task StartAsync_WhenPersistentFailuresReachTheThreshold_OpensTheCircuitAndStops()
    {
        // Arrange
        var client = new PollingFakeClient(100);
        var lifetime = new RecordingApplicationLifetime();
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        client.FailNext(new ApiRequestException("unauthorized", 401));

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client,
            services =>
            {
                services.AddSingleton<IHostApplicationLifetime>(lifetime);
                services.AddSingleton<TimeProvider>(clock);
            });

        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var tracker = provider.GetRequiredService<BotHealthTracker>();
        var ct = TestContext.Current.CancellationToken;

        // Act
        await polling.StartAsync(ct);
        await WaitForFailuresAsync(tracker, 1, ct);
        client.FailNext(new ApiRequestException("unauthorized", 401));
        await Task.Delay(50, ct);
        clock.Advance(PollingRetryPolicy.MaxDelay + TimeSpan.FromSeconds(1));
        await WaitForFailuresAsync(tracker, 2, ct);
        client.FailNext(new ApiRequestException("unauthorized", 401));
        await Task.Delay(50, ct);
        clock.Advance(PollingRetryPolicy.MaxDelay + TimeSpan.FromSeconds(1));
        await WaitForFailuresAsync(tracker, 3, ct);
        await lifetime.StopRequested.WaitAsync(TimeSpan.FromSeconds(5), ct);

        var state = tracker.Get("main");

        await polling.StopAsync(ct);

        // Assert
        Assert.Equal(PollingRetryPolicy.CircuitBreakerThreshold, state.ConsecutiveFailures);
        Assert.False(state.IsRunning);
        Assert.Equal(1, lifetime.StopCount);
    }

    [Fact]
    public async Task StartAsync_WhenTransientFailuresPrecedePersistentFailure_DoesNotOpenTheCircuit()
    {
        // Arrange
        var client = new PollingFakeClient(100);
        var lifetime = new RecordingApplicationLifetime();
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        client.FailNext(new ApiRequestException("boom", 500));

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("test_bot")),
            client,
            services =>
            {
                services.AddSingleton<IHostApplicationLifetime>(lifetime);
                services.AddSingleton<TimeProvider>(clock);
            });

        var polling = provider.GetServices<IHostedService>().OfType<BotPollingService>().Single();
        var tracker = provider.GetRequiredService<BotHealthTracker>();
        var ct = TestContext.Current.CancellationToken;

        // Act
        await polling.StartAsync(ct);
        await WaitForFailuresAsync(tracker, 1, ct);
        client.FailNext(new ApiRequestException("boom", 500));
        await Task.Delay(50, ct);
        clock.Advance(TimeSpan.FromSeconds(5));
        await WaitForFailuresAsync(tracker, 2, ct);
        client.FailNext(new ApiRequestException("unauthorized", 401));
        await Task.Delay(50, ct);
        clock.Advance(TimeSpan.FromSeconds(5));
        await WaitForFailuresAsync(tracker, 3, ct);

        var state = tracker.Get("main");

        await polling.StopAsync(ct);

        // Assert
        Assert.Equal(3, state.ConsecutiveFailures);
        Assert.True(state.IsRunning);
        Assert.Equal(0, lifetime.StopCount);
    }

    private static async Task WaitForFailuresAsync(
        BotHealthTracker tracker,
        int failures,
        CancellationToken ct)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            var current = tracker.Get("main");

            if (current.ConsecutiveFailures >= failures)
            {
                return;
            }

            await Task.Delay(10, ct);
        }

        var state = tracker.Get("main");

        Assert.Fail($"Expected at least {failures} failures, observed {state.ConsecutiveFailures}.");
    }

    private static async Task WaitForGetUpdatesAsync(
        PollingFakeClient client,
        int count,
        CancellationToken ct)
    {
        for (var attempt = 0; attempt < 100 && client.GetUpdatesCount < count; attempt++)
        {
            await Task.Delay(50, ct);
        }

        Assert.True(client.GetUpdatesCount >= count);
    }

    private static ServiceProvider CreateProvider(
        Action<TriviumBuilder> configure,
        ITelegramBotClient client,
        Action<IServiceCollection>? configureServices = null)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<PollingRecordingApplication>(configure);
        services.Replace(ServiceDescriptor.KeyedSingleton("main", client));
        configureServices?.Invoke(services);

        return services.BuildServiceProvider();
    }

    private static ServiceProvider CreateDrainProvider(
        ITelegramBotClient client,
        Action<IServiceCollection> configureServices)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<DrainApplication>(builder => builder.AddBot(
            "main",
            bot => bot
                .UsePolling()
                .WithToken("100:secret")
                .WithUsername("test_bot")));

        services.Replace(ServiceDescriptor.KeyedSingleton("main", client));
        configureServices(services);

        return services.BuildServiceProvider();
    }

    private sealed class DelegateIngressFilter(Func<BotId, Update, CancellationToken, IngressOutcome> filter)
        : IUpdateIngressFilter
    {
        public ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
        {
            return new ValueTask<IngressOutcome>(filter(botId, update, ct));
        }
    }

    private sealed class FailingDeduplicator : IUpdateDeduplicator
    {
        public ValueTask<DeduplicationResult> TryBeginAsync(BotId botId, UpdateId updateId, CancellationToken ct)
        {
            throw new InvalidOperationException("backend down");
        }

        public ValueTask CompleteAsync(BotId botId, UpdateId updateId, CancellationToken ct)
        {
            throw new InvalidOperationException("backend down");
        }

        public ValueTask AbandonAsync(BotId botId, UpdateId updateId, CancellationToken ct)
        {
            throw new InvalidOperationException("backend down");
        }
    }
}
