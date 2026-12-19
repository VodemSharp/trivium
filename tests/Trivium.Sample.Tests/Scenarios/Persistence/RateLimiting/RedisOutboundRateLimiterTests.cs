using System.Diagnostics;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Trivium.Hosting.RateLimiting;
using Trivium.Identifiers;
using Trivium.RateLimiting;
using Trivium.Sample.Redis.Services;
using ChatId = Trivium.Identifiers.ChatId;

namespace Trivium.Sample.Tests.Scenarios.Persistence.RateLimiting;

[Collection(PersistenceCollectionDefinition.Name)]
public sealed class RedisOutboundRateLimiterTests(PersistenceFixture fixture)
{
    private static int _botSequence = 990_000;

    private readonly IDatabase _database = fixture.CreateRedisDatabase();

    [Fact]
    public async Task AcquireAsync_AppliesTheAggregateWindow()
    {
        // Arrange
        var botId = NextBotId();
        var options = new OutboundRateLimitOptions
        {
            AggregateLimit = 1,
            AggregatePeriod = TimeSpan.FromMilliseconds(300),
            QueueLimit = 0
        };

        var limiter = CreateLimiter(options);
        var request = new OutboundRequest(botId, "sendMessage");

        // Act
        var first = await limiter.AcquireAsync(request, TestContext.Current.CancellationToken);

        var second = await limiter.AcquireAsync(request, TestContext.Current.CancellationToken);

        await Task.Delay(TimeSpan.FromMilliseconds(350), TestContext.Current.CancellationToken);

        var afterWindow = await limiter.AcquireAsync(request, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, first);
        Assert.Equal(OutboundRateLimitResult.Rejected, second);
        Assert.Equal(OutboundRateLimitResult.Acquired, afterWindow);
    }

    [Fact]
    public async Task AcquireAsync_AppliesThePrivateChatWindowPerChat()
    {
        // Arrange
        var botId = NextBotId();
        var options = new OutboundRateLimitOptions
        {
            AggregateLimit = 100,
            PrivateChatLimit = 1,
            PrivateChatPeriod = TimeSpan.FromMilliseconds(300),
            QueueLimit = 0
        };

        var limiter = CreateLimiter(options);
        var chatOne = new OutboundRequest(botId, "sendMessage", new ChatId(101));
        var chatTwo = new OutboundRequest(botId, "sendMessage", new ChatId(102));

        // Act
        var firstChatFirst = await limiter.AcquireAsync(chatOne, TestContext.Current.CancellationToken);

        var firstChatSecond = await limiter.AcquireAsync(chatOne, TestContext.Current.CancellationToken);

        var secondChat = await limiter.AcquireAsync(chatTwo, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, firstChatFirst);
        Assert.Equal(OutboundRateLimitResult.Rejected, firstChatSecond);
        Assert.Equal(OutboundRateLimitResult.Acquired, secondChat);
    }

    [Fact]
    public async Task AcquireAsync_AppliesTheGroupWindowPerNegativeChat()
    {
        // Arrange
        var botId = NextBotId();
        var options = new OutboundRateLimitOptions
        {
            AggregateLimit = 100,
            GroupLimit = 2,
            GroupPeriod = TimeSpan.FromMilliseconds(300),
            QueueLimit = 0
        };

        var limiter = CreateLimiter(options);
        var group = new OutboundRequest(botId, "sendMessage", new ChatId(-100123));
        var otherGroup = new OutboundRequest(botId, "sendMessage", new ChatId(-100456));

        // Act
        var first = await limiter.AcquireAsync(group, TestContext.Current.CancellationToken);

        var second = await limiter.AcquireAsync(group, TestContext.Current.CancellationToken);

        var third = await limiter.AcquireAsync(group, TestContext.Current.CancellationToken);

        var other = await limiter.AcquireAsync(otherGroup, TestContext.Current.CancellationToken);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, first);
        Assert.Equal(OutboundRateLimitResult.Acquired, second);
        Assert.Equal(OutboundRateLimitResult.Rejected, third);
        Assert.Equal(OutboundRateLimitResult.Acquired, other);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheQueueHasRoom_WaitsForTheRedisWindow()
    {
        // Arrange
        var botId = NextBotId();
        var options = new OutboundRateLimitOptions
        {
            AggregateLimit = 1,
            AggregatePeriod = TimeSpan.FromMilliseconds(200),
            QueueLimit = 1
        };

        var limiter = CreateLimiter(options);
        var request = new OutboundRequest(botId, "sendMessage");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

        await limiter.AcquireAsync(request, timeout.Token);
        var started = Stopwatch.GetTimestamp();

        // Act
        var second = await limiter.AcquireAsync(request, timeout.Token);
        var elapsed = Stopwatch.GetElapsedTime(started);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, second);
        Assert.True(elapsed >= TimeSpan.FromMilliseconds(150), $"Elapsed: {elapsed}");
    }

    private static BotId NextBotId()
    {
        return new BotId(Interlocked.Increment(ref _botSequence));
    }

    private RedisOutboundRateLimiter CreateLimiter(OutboundRateLimitOptions options)
    {
        return new RedisOutboundRateLimiter(_database, Options.Create(options));
    }
}
