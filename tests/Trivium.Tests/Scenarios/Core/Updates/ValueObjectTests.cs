using Trivium.Identifiers;

namespace Trivium.Tests.Scenarios.Core.Updates;

public sealed class ValueObjectTests
{
    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void BotId_RejectsNonPositiveValues(long value)
    {
        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new BotId(value));
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public void UserId_RejectsNonPositiveValues(long value)
    {
        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new UserId(value));
    }

    [Fact]
    public void ChatId_RejectsZero()
    {
        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new ChatId(0));
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(-1001L)]
    public void ChatId_AcceptsPositiveAndNegativeValues(long value)
    {
        // Act
        var chatId = new ChatId(value);

        // Assert
        Assert.Equal(value, chatId.Value);
    }

    [Fact]
    public void MessageId_RejectsNegativeValues()
    {
        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new MessageId(-1));
    }

    [Fact]
    public void MessageId_AcceptsZeroForEphemeralAndScheduledMessages()
    {
        // Act
        var messageId = new MessageId(0);

        // Assert
        Assert.Equal(0, messageId.Value);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void UpdateId_RejectsNonPositiveValues(int value)
    {
        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new UpdateId(value));
    }

    [Fact]
    public void RouteId_RejectsNegativeValues()
    {
        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => new RouteId(-1));
    }

    [Fact]
    public void Identifiers_RoundTripThroughExplicitConversions()
    {
        // Act
        var botId = new BotId(42);
        var userId = new UserId(43);
        var chatId = new ChatId(-1001);
        var messageId = new MessageId(7);
        var updateId = new UpdateId(8);
        var routeId = new RouteId(9);

        // Assert
        Assert.Equal(42L, (long)botId);
        Assert.Equal(43L, (long)userId);
        Assert.Equal(-1001L, (long)chatId);
        Assert.Equal(7, (int)messageId);
        Assert.Equal(8, (int)updateId);
        Assert.Equal(9, (int)routeId);

        Assert.Equal(botId, (BotId)42L);
        Assert.Equal(userId, (UserId)43L);
        Assert.Equal(chatId, (ChatId)(-1001L));
        Assert.Equal(messageId, (MessageId)7);
        Assert.Equal(updateId, (UpdateId)8);
        Assert.Equal(routeId, (RouteId)9);
    }

    [Fact]
    public void Identifiers_ExplicitConversionsRejectInvalidValues()
    {
        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => (UserId)0L);
        Assert.Throws<ArgumentOutOfRangeException>(() => (UserId)(-1L));
        Assert.Throws<ArgumentOutOfRangeException>(() => (ChatId)0L);
    }

    [Fact]
    public void Identifiers_FormatAsInvariantNumbers()
    {
        // Assert
        Assert.Equal("42", new BotId(42).ToString());
        Assert.Equal("-1001", new ChatId(-1001).ToString());
        Assert.Equal("7", new MessageId(7).ToString());
    }
}
