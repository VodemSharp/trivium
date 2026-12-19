using Trivium.Hosting.RateLimiting;
using Trivium.Identifiers;
using ChatId = Trivium.Identifiers.ChatId;

namespace Trivium.Tests.Scenarios.Hosting.RateLimiting;

public sealed class OutboundRequestTests
{
    [Fact]
    public void OutboundRequest_WithPrivateChat_IsNotAGroup()
    {
        // Act
        var request = new OutboundRequest(new BotId(1), "sendMessage", new ChatId(42));

        // Assert
        Assert.True(request.HasChat);
        Assert.False(request.IsGroup);
        Assert.Equal("42", request.ChatKey);
        Assert.Equal(new ChatId(42), request.ChatId);
        Assert.Null(request.ChatUsername);
    }

    [Fact]
    public void OutboundRequest_WithNegativeChat_IsAGroup()
    {
        // Act
        var request = new OutboundRequest(new BotId(1), "sendMessage", new ChatId(-100123));

        // Assert
        Assert.True(request.HasChat);
        Assert.True(request.IsGroup);
        Assert.Equal("-100123", request.ChatKey);
    }

    [Fact]
    public void OutboundRequest_WithUsername_NormalizesAndTreatsAsAGroupTarget()
    {
        // Act
        var request = new OutboundRequest(new BotId(1), "sendMessage", chatUsername: " @team ");

        // Assert
        Assert.True(request.HasChat);
        Assert.True(request.IsGroup);
        Assert.Equal("team", request.ChatUsername);
        Assert.Equal("@team", request.ChatKey);
        Assert.Null(request.ChatId);
    }

    [Fact]
    public void OutboundRequest_WithoutAChat_IsBotLevel()
    {
        // Act
        var request = new OutboundRequest(new BotId(1), "getMe");

        // Assert
        Assert.False(request.HasChat);
        Assert.False(request.IsGroup);
        Assert.Null(request.ChatKey);
    }

    [Fact]
    public void OutboundRequest_WhenMethodNameIsEmpty_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new OutboundRequest(new BotId(1), " "));

        // Assert
        Assert.Equal("methodName", exception.ParamName);
    }

    [Fact]
    public void OutboundRequest_WithBothChatIdAndUsername_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new OutboundRequest(new BotId(1), "sendMessage", new ChatId(42), "team"));

        // Assert
        Assert.Equal("chatUsername", exception.ParamName);
    }
}
