using Microsoft.Extensions.Time.Testing;
using Trivium.Exceptions;
using Trivium.Hosting.RateLimiting;
using Trivium.Identifiers;
using Trivium.RateLimiting;
using ChatId = Trivium.Identifiers.ChatId;

namespace Trivium.Tests.RateLimiting;

public sealed class InMemoryOutboundRateLimiterTests
{
    private static readonly DateTimeOffset _now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
    private static readonly BotId _bot = new(1);

    private readonly FakeTimeProvider _clock = new(_now);

    [Fact]
    public async Task AcquireAsync_WhenTheAggregateLimitIsFullWithNoQueue_Rejects()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions
        {
            AggregateLimit = 1,
            AggregatePeriod = TimeSpan.FromSeconds(1),
            QueueLimit = 0
        });

        var request = CreateRequest();

        // Act
        var first = await limiter.AcquireAsync(request, CancellationToken.None);
        var second = await limiter.AcquireAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, first);
        Assert.Equal(OutboundRateLimitResult.Rejected, second);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheAggregateWindowElapses_AcquiresAgain()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions
        {
            AggregateLimit = 1,
            AggregatePeriod = TimeSpan.FromSeconds(1),
            QueueLimit = 0
        });

        var request = CreateRequest();

        await limiter.AcquireAsync(request, CancellationToken.None);

        // Act
        _clock.Advance(TimeSpan.FromSeconds(1));
        var result = await limiter.AcquireAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, result);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheQueueHasRoom_WaitsForTheNextWindow()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions
        {
            AggregateLimit = 1,
            AggregatePeriod = TimeSpan.FromSeconds(1),
            QueueLimit = 1
        });

        var request = CreateRequest();

        await limiter.AcquireAsync(request, CancellationToken.None);

        // Act
        var pending = limiter.AcquireAsync(request, CancellationToken.None).AsTask();

        Assert.False(pending.IsCompleted);

        _clock.Advance(TimeSpan.FromSeconds(1));
        var result = await pending;

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, result);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheQueueIsFull_Rejects()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions
        {
            AggregateLimit = 1,
            AggregatePeriod = TimeSpan.FromSeconds(1),
            QueueLimit = 1
        });

        var request = CreateRequest();
        using var cts = new CancellationTokenSource();

        await limiter.AcquireAsync(request, CancellationToken.None);
        var pending = limiter.AcquireAsync(request, cts.Token).AsTask();

        // Act
        var rejected = await limiter.AcquireAsync(request, CancellationToken.None);

        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Rejected, rejected);
    }

    [Fact]
    public async Task AcquireAsync_WhenCanceledWhileWaiting_ThrowsAndReleasesTheQueueSlot()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions
        {
            AggregateLimit = 1,
            AggregatePeriod = TimeSpan.FromSeconds(1),
            QueueLimit = 1
        });

        var request = CreateRequest();
        using var cts = new CancellationTokenSource();

        await limiter.AcquireAsync(request, CancellationToken.None);
        var canceled = limiter.AcquireAsync(request, cts.Token).AsTask();

        // Act
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled);

        var next = limiter.AcquireAsync(request, CancellationToken.None).AsTask();

        Assert.False(next.IsCompleted);

        _clock.Advance(TimeSpan.FromSeconds(1));
        var result = await next;

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, result);
    }

    [Fact]
    public async Task AcquireAsync_WhenThePrivateChatLimitIsFull_SeparatesChats()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions
        {
            AggregateLimit = 100,
            PrivateChatLimit = 1,
            PrivateChatPeriod = TimeSpan.FromSeconds(1),
            QueueLimit = 0
        });

        var chatOne = CreateRequest(new ChatId(101));
        var chatTwo = CreateRequest(new ChatId(102));

        // Act
        var first = await limiter.AcquireAsync(chatOne, CancellationToken.None);
        var sameChat = await limiter.AcquireAsync(chatOne, CancellationToken.None);
        var otherChat = await limiter.AcquireAsync(chatTwo, CancellationToken.None);

        _clock.Advance(TimeSpan.FromSeconds(1));
        var afterWindow = await limiter.AcquireAsync(chatOne, CancellationToken.None);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, first);
        Assert.Equal(OutboundRateLimitResult.Rejected, sameChat);
        Assert.Equal(OutboundRateLimitResult.Acquired, otherChat);
        Assert.Equal(OutboundRateLimitResult.Acquired, afterWindow);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheGroupLimitIsFull_AppliesToNegativeChatsAndUsernames()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions
        {
            AggregateLimit = 100,
            GroupLimit = 2,
            GroupPeriod = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });

        var group = CreateRequest(new ChatId(-100123));
        var otherGroup = CreateRequest(new ChatId(-100456));
        var usernameGroup = CreateRequest(chatUsername: "@announcements");

        // Act
        await limiter.AcquireAsync(group, CancellationToken.None);
        await limiter.AcquireAsync(group, CancellationToken.None);
        var rejected = await limiter.AcquireAsync(group, CancellationToken.None);
        var other = await limiter.AcquireAsync(otherGroup, CancellationToken.None);
        var usernameFirst = await limiter.AcquireAsync(usernameGroup, CancellationToken.None);
        var usernameSecond = await limiter.AcquireAsync(usernameGroup, CancellationToken.None);
        var usernameRejected = await limiter.AcquireAsync(usernameGroup, CancellationToken.None);

        _clock.Advance(TimeSpan.FromMinutes(1));
        var afterWindow = await limiter.AcquireAsync(group, CancellationToken.None);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Rejected, rejected);
        Assert.Equal(OutboundRateLimitResult.Acquired, other);
        Assert.Equal(OutboundRateLimitResult.Acquired, usernameFirst);
        Assert.Equal(OutboundRateLimitResult.Acquired, usernameSecond);
        Assert.Equal(OutboundRateLimitResult.Rejected, usernameRejected);
        Assert.Equal(OutboundRateLimitResult.Acquired, afterWindow);
    }

    [Fact]
    public async Task AcquireAsync_ScopesLimitsPerBot()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions
        {
            AggregateLimit = 1,
            AggregatePeriod = TimeSpan.FromSeconds(1),
            QueueLimit = 0
        });

        var firstBot = CreateRequest(botId: new BotId(1));
        var secondBot = CreateRequest(botId: new BotId(2));

        // Act
        var first = await limiter.AcquireAsync(firstBot, CancellationToken.None);
        var second = await limiter.AcquireAsync(secondBot, CancellationToken.None);
        var firstAgain = await limiter.AcquireAsync(firstBot, CancellationToken.None);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, first);
        Assert.Equal(OutboundRateLimitResult.Acquired, second);
        Assert.Equal(OutboundRateLimitResult.Rejected, firstAgain);
    }

    [Fact]
    public async Task AcquireAsync_WithoutAChatTarget_UsesOnlyTheAggregateLimit()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions
        {
            AggregateLimit = 2,
            AggregatePeriod = TimeSpan.FromSeconds(1),
            QueueLimit = 0
        });

        var request = new OutboundRequest(_bot, "getMe");

        // Act
        var first = await limiter.AcquireAsync(request, CancellationToken.None);
        var second = await limiter.AcquireAsync(request, CancellationToken.None);
        var third = await limiter.AcquireAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, first);
        Assert.Equal(OutboundRateLimitResult.Acquired, second);
        Assert.Equal(OutboundRateLimitResult.Rejected, third);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheChatCapacityIsFull_EvictsTheOldestChatWindow()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions
        {
            AggregateLimit = 100,
            PrivateChatLimit = 1,
            PrivateChatPeriod = TimeSpan.FromSeconds(1),
            ChatCapacity = 1,
            QueueLimit = 0
        });

        var firstChat = CreateRequest(new ChatId(101));
        var secondChat = CreateRequest(new ChatId(102));

        await limiter.AcquireAsync(firstChat, CancellationToken.None);

        // Act
        var second = await limiter.AcquireAsync(secondChat, CancellationToken.None);
        var firstAgain = await limiter.AcquireAsync(firstChat, CancellationToken.None);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Acquired, second);
        Assert.Equal(OutboundRateLimitResult.Acquired, firstAgain);
    }

    [Fact]
    public async Task AcquireAsync_WhenTheTokenIsCanceled_Throws()
    {
        // Arrange
        var limiter = CreateLimiter(new OutboundRateLimitOptions());
        using var cts = new CancellationTokenSource();

        await cts.CancelAsync();

        // Act & Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => limiter.AcquireAsync(CreateRequest(), cts.Token).AsTask());
    }

    [Fact]
    public async Task Constructor_SnapshotsTheOptions()
    {
        // Arrange
        var options = new OutboundRateLimitOptions
        {
            AggregateLimit = 1,
            AggregatePeriod = TimeSpan.FromSeconds(1),
            QueueLimit = 0
        };

        var limiter = new InMemoryOutboundRateLimiter(options, _clock);
        var request = CreateRequest();

        await limiter.AcquireAsync(request, CancellationToken.None);

        options.AggregateLimit = 100;
        options.QueueLimit = 100;

        // Act
        var second = await limiter.AcquireAsync(request, CancellationToken.None);

        // Assert
        Assert.Equal(OutboundRateLimitResult.Rejected, second);
    }

    [Fact]
    public void Constructor_WhenOptionsIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new InMemoryOutboundRateLimiter(null!));

        // Assert
        Assert.Equal("options", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithANonPositiveLimit_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => new InMemoryOutboundRateLimiter(new OutboundRateLimitOptions
            {
                AggregateLimit = 0
            }));

        // Assert
        Assert.Contains("aggregate limit", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_WithANonPositivePeriod_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => new InMemoryOutboundRateLimiter(new OutboundRateLimitOptions
            {
                GroupPeriod = TimeSpan.Zero
            }));

        // Assert
        Assert.Contains("group period", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_WithANegativeQueueLimit_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumConfigurationException>(
            () => new InMemoryOutboundRateLimiter(new OutboundRateLimitOptions
            {
                QueueLimit = -1
            }));

        // Assert
        Assert.Contains("queue limit", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    private static OutboundRequest CreateRequest(
        ChatId? chatId = null,
        string? chatUsername = null,
        BotId? botId = null)
    {
        return new OutboundRequest(botId ?? _bot, "sendMessage", chatId, chatUsername);
    }

    private InMemoryOutboundRateLimiter CreateLimiter(OutboundRateLimitOptions options)
    {
        return new InMemoryOutboundRateLimiter(options, _clock);
    }
}
