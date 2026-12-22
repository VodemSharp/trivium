using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Exceptions;
using Trivium.Hosting;
using Trivium.Hosting.Bots;
using Trivium.Hosting.Configuration;
using Trivium.Identifiers;
using Trivium.Testing.Builders;
using Trivium.Testing.Fakes;

namespace Trivium.Tests.Scenarios.Hosting.Bots;

public sealed class BotIdentityServiceTests
{
    [Fact]
    public async Task StartAsync_WhenNoUsernameIsConfigured_ResolvesItAndNormalizesMentions()
    {
        // Arrange
        IdentityRecordingApplication.Reset();

        var client = new FakeTelegramBotClient(100);
        client.Enqueue(new BotFullInfo
        {
            Id = 100,
            Username = "resolved_bot",
            FirstName = "Bot"
        });

        await using var provider = CreateProvider(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")),
            "main",
            client);

        var service = provider.GetServices<IHostedService>().OfType<BotIdentityService>().Single();

        // Act
        await service.StartAsync(CancellationToken.None);

        // Assert
        var registry = provider.GetRequiredService<IBotRegistry>();

        Assert.True(registry.TryFindByName("main", out var descriptor));
        Assert.NotNull(descriptor);
        Assert.Equal("resolved_bot", descriptor.Username);

        var dispatcher = provider.GetRequiredKeyedService<IUpdateDispatcher>("main");

        await dispatcher.DispatchAsync(
            new BotId(100),
            UpdateBuilder.CreateMessage("/start@resolved_bot"),
            CancellationToken.None);

        Assert.Equal(1, IdentityRecordingApplication.InvokedCount);
    }

    [Fact]
    public async Task StartAsync_WhenTheUsernameIsConfigured_DoesNotCallGetMe()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);

        await using var provider = CreateProvider(
            builder => builder.AddBot(
                "main",
                bot => bot
                    .UsePolling()
                    .WithToken("100:secret")
                    .WithUsername("configured_bot")),
            "main",
            client);

        var service = provider.GetServices<IHostedService>().OfType<BotIdentityService>().Single();

        // Act
        await service.StartAsync(CancellationToken.None);

        // Assert
        var registry = provider.GetRequiredService<IBotRegistry>();

        Assert.True(registry.TryFindByName("main", out var descriptor));
        Assert.NotNull(descriptor);
        Assert.Equal("configured_bot", descriptor.Username);
        Assert.Empty(client.Requests);
    }

    [Fact]
    public async Task StartAsync_WhenGetMeReturnsNoUsername_Throws()
    {
        // Arrange
        var client = new FakeTelegramBotClient(100);
        client.Enqueue(new BotFullInfo
        {
            Id = 100,
            FirstName = "Bot"
        });

        await using var provider = CreateProvider(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")),
            "main",
            client);

        var service = provider.GetServices<IHostedService>().OfType<BotIdentityService>().Single();

        // Act
        var exception = await Assert.ThrowsAsync<TriviumConfigurationException>(
            () => service.StartAsync(CancellationToken.None));

        // Assert
        Assert.Contains("did not report a username", exception.Message);
    }

    [Fact]
    public async Task StartAsync_WhenGetMeReturnsNull_Throws()
    {
        // Arrange
        var client = new NullIdentityBotClient();

        await using var provider = CreateProvider(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")),
            "main",
            client);

        var service = provider.GetServices<IHostedService>().OfType<BotIdentityService>().Single();

        // Act
        var exception = await Assert.ThrowsAsync<TriviumConfigurationException>(
            () => service.StartAsync(CancellationToken.None));

        // Assert
        Assert.Contains("did not report a username", exception.Message);
    }

    private static ServiceProvider CreateProvider(
        Action<TriviumBuilder> configure,
        string botName,
        ITelegramBotClient client)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddTrivium<IdentityRecordingApplication>(configure);
        services.Replace(ServiceDescriptor.KeyedSingleton(botName, client));

        return services.BuildServiceProvider();
    }

    private sealed class NullIdentityBotClient : ITelegramBotClient
    {
        public long BotId => 100;
        public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
        public IExceptionParser ExceptionsParser { get; set; } = new DefaultExceptionParser();
        public bool LocalBotServer => false;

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

        public Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
        {
            if (typeof(T) != typeof(BotFullInfo))
            {
                throw new InvalidOperationException("Only GetMe is expected.");
            }

            var response = Task.FromResult<BotFullInfo?>(null);

            return (Task<T>)(object)response;
        }

        public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
        {
            return Task.CompletedTask;
        }

        public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
        {
            return Task.CompletedTask;
        }

        public Task<bool> TestApi(CancellationToken ct)
        {
            return Task.FromResult(true);
        }
    }
}
