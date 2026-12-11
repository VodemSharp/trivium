using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Hosting;
using Trivium.Hosting.Configuration;
using Trivium.Hosting.Polling;
using Trivium.Testing;

namespace Trivium.Tests.Hosting;

public sealed class BotPollingServiceTests
{
    [Fact]
    public async Task StartAsync_ReceivesDispatchesAndStopsOnCancellation()
    {
        // Arrange
        PollingRecordingApplication.Reset();

        var update = UpdateBuilder.CreateMessage();
        var client = new PollingFakeClient([update]);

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
        Assert.NotNull(client.LastGetUpdates);
        Assert.Equal(new[]
        {
            UpdateType.Message
        }, client.LastGetUpdates.AllowedUpdates);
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

    private sealed class PollingFakeClient : ITelegramBotClient
    {
        private readonly FakeTelegramBotClient _inner = new(100);
        private readonly Update[] _updates;
        private int _calls;

        internal PollingFakeClient(Update[] updates)
        {
            _updates = updates;
        }

        internal GetUpdatesRequest? LastGetUpdates { get; private set; }

        public long BotId => _inner.BotId;

        public bool LocalBotServer => _inner.LocalBotServer;

        public TimeSpan Timeout
        {
            get => _inner.Timeout;
            set => _inner.Timeout = value;
        }

        public IExceptionParser ExceptionsParser
        {
            get => _inner.ExceptionsParser;
            set => _inner.ExceptionsParser = value;
        }

        event AsyncEventHandler<ApiRequestEventArgs>? ITelegramBotClient.OnMakingApiRequest
        {
            add { }
            remove { }
        }

        event AsyncEventHandler<ApiResponseEventArgs>? ITelegramBotClient.OnApiResponseReceived
        {
            add { }
            remove { }
        }

        public async Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
        {
            if (request is not GetUpdatesRequest getUpdates)
            {
                return default!;
            }

            LastGetUpdates = getUpdates;

            if (Interlocked.Increment(ref _calls) == 1)
            {
                return (T)(object)_updates;
            }

            await Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, ct);

            return default!;
        }

        public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
        {
            return _inner.DownloadFile(filePath, destination, ct);
        }

        public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
        {
            return _inner.DownloadFile(file, destination, ct);
        }

        public Task<bool> TestApi(CancellationToken ct)
        {
            return _inner.TestApi(ct);
        }
    }
}
