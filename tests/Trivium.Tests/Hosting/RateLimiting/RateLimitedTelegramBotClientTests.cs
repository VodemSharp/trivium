using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Exceptions;
using Trivium.Hosting;
using Trivium.Hosting.RateLimiting;
using Trivium.Hosting.Telemetry;
using Trivium.Identifiers;
using Trivium.RateLimiting;
using Trivium.Testing;
using Trivium.Tests.Hosting.TestApplications;
using ChatId = Trivium.Identifiers.ChatId;

namespace Trivium.Tests.Hosting.RateLimiting;

public sealed class RateLimitedTelegramBotClientTests
{
    [Fact]
    public async Task SendRequest_WhenTheLimiterRejects_ThrowsWithoutCallingTelegram()
    {
        // Arrange
        var fake = new FakeTelegramBotClient(100);
        var limiter = new RecordingLimiter(OutboundRateLimitResult.Rejected);
        var client = new RateLimitedTelegramBotClient(fake, limiter, new BotId(100));
        var request = new SendMessageRequest
        {
            ChatId = new Telegram.Bot.Types.ChatId(42),
            Text = "hello"
        };

        // Act
        var exception = await Assert.ThrowsAsync<TriviumRateLimitException>(
            () => client.SendRequest(request, CancellationToken.None));

        // Assert
        Assert.Contains("rate limiter", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(fake.Requests);
        var observed = Assert.Single(limiter.Requests);

        Assert.Equal(new BotId(100), observed.BotId);
        Assert.Equal("sendMessage", observed.MethodName);
        Assert.Equal(new ChatId(42), observed.ChatId);
        Assert.False(observed.IsGroup);
    }

    [Fact]
    public async Task SendRequest_WhenTheLimiterAcquires_ForwardsTheRequestAndDescribesTheChat()
    {
        // Arrange
        var fake = new FakeTelegramBotClient(100);
        var message = CreateMessage();
        fake.Enqueue(message);
        var limiter = new RecordingLimiter(OutboundRateLimitResult.Acquired);
        var client = new RateLimitedTelegramBotClient(fake, limiter, new BotId(100));
        var request = new SendMessageRequest
        {
            ChatId = new Telegram.Bot.Types.ChatId(-100123),
            Text = "hello"
        };

        // Act
        var result = await client.SendRequest(request, CancellationToken.None);

        // Assert
        Assert.Same(message, result);
        var observed = Assert.Single(limiter.Requests);

        Assert.Equal("sendMessage", observed.MethodName);
        Assert.True(observed.HasChat);
        Assert.True(observed.IsGroup);
        Assert.Equal(new ChatId(-100123), observed.ChatId);
    }

    [Fact]
    public async Task TestApi_WhenTheLimiterAcquires_ForwardsWithoutAChatTarget()
    {
        // Arrange
        var fake = new FakeTelegramBotClient(100);
        fake.Enqueue(true);
        var limiter = new RecordingLimiter(OutboundRateLimitResult.Acquired);
        var client = new RateLimitedTelegramBotClient(fake, limiter, new BotId(100));

        // Act
        var result = await client.TestApi(CancellationToken.None);

        // Assert
        Assert.True(result);
        var observed = Assert.Single(limiter.Requests);

        Assert.Equal("testApi", observed.MethodName);
        Assert.False(observed.HasChat);
    }

    [Fact]
    public void AddOutboundRateLimiting_DecoratesTheRegisteredTelegramClient()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTrivium<HealthyApplication>(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")));

        services.AddOutboundRateLimiting();

        using var provider = services.BuildServiceProvider();

        // Act
        var client = provider.GetRequiredKeyedService<ITelegramBotClient>("main");

        // Assert
        Assert.IsType<RateLimitedTelegramBotClient>(client);
    }

    [Fact]
    public void AddTrivium_WithoutOutboundRateLimiting_DoesNotDecorateWithARateLimiter()
    {
        // Arrange
        var services = new ServiceCollection();

        services.AddTrivium<HealthyApplication>(
            builder => builder.AddBot("main", bot => bot.UsePolling().WithToken("100:secret")));

        using var provider = services.BuildServiceProvider();

        // Act
        var client = provider.GetRequiredKeyedService<ITelegramBotClient>("main");

        // Assert
        Assert.IsType<InstrumentedTelegramBotClient>(client);
    }

    private static Message CreateMessage()
    {
        return new Message
        {
            Id = 1,
            Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Chat = new Chat
            {
                Id = 100,
                Type = ChatType.Private,
                FirstName = "Tester"
            }
        };
    }

    private sealed class RecordingLimiter(OutboundRateLimitResult result) : IOutboundRateLimiter
    {
        internal List<OutboundRequest> Requests { get; } = [];

        public ValueTask<OutboundRateLimitResult> AcquireAsync(OutboundRequest request, CancellationToken ct)
        {
            Requests.Add(request);

            return ValueTask.FromResult(result);
        }
    }
}
