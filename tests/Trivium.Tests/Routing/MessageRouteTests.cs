using Trivium.Exceptions;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Routing;

public sealed class MessageRouteTests
{
    [Fact]
    public void MessageRoute_WhenKindIsUnknown_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new MessageRoute(UpdateKind.Unknown, "/start"));

        // Assert
        Assert.Contains("UpdateKind.Unknown", exception.Message);
    }

    [Fact]
    public void MessageRoute_WhenKindCarriesNoMessage_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new MessageRoute(UpdateKind.Poll, "question"));

        // Assert
        Assert.Contains("carries no message", exception.Message);
    }

    [Theory]
    [InlineData(UpdateKind.Message)]
    [InlineData(UpdateKind.EditedMessage)]
    [InlineData(UpdateKind.ChannelPost)]
    [InlineData(UpdateKind.EditedChannelPost)]
    [InlineData(UpdateKind.BusinessMessage)]
    [InlineData(UpdateKind.EditedBusinessMessage)]
    [InlineData(UpdateKind.GuestMessage)]
    public void MessageRoute_AcceptsEveryMessageKind(UpdateKind kind)
    {
        // Act
        var route = new MessageRoute(kind, "/start");

        // Assert
        Assert.Equal(kind, route.Kind);
    }

    [Theory]
    [InlineData("/start")]
    [InlineData("/start now")]
    [InlineData("menu")]
    public void MessageRoute_KeepsTheTemplate(string text)
    {
        // Act
        var route = new MessageRoute(UpdateKind.Message, text);

        // Assert
        Assert.Equal(text, route.Text);
        Assert.False(route.IgnoreCase);
    }

    [Fact]
    public void MessageRoute_WhenIgnoreCaseIsRequested_ReportsIt()
    {
        // Act
        var route = new MessageRoute(UpdateKind.Message, "/START", ignoreCase: true);

        // Assert
        Assert.True(route.IgnoreCase);
    }

    [Fact]
    public void MessageRoute_ReadsOneParameterPerSegment()
    {
        // Act
        var route = new MessageRoute(UpdateKind.Message, "/move {direction} {steps}");

        // Assert
        Assert.Equal(["direction", "steps"], route.Parameters);
    }

    [Fact]
    public void MessageRoute_ReportsCatalogMetadata()
    {
        // Act
        var route = new MessageRoute(UpdateKind.Message, "/secret")
        {
            Description = "Hidden command",
            Order = 7,
            Hidden = true
        };

        // Assert
        Assert.Equal("Hidden command", route.Description);
        Assert.Equal(7, route.Order);
        Assert.True(route.Hidden);
    }

    [Fact]
    public void MessageRoute_WhenTemplateIsEmpty_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new MessageRoute(UpdateKind.Message, " "));

        // Assert
        Assert.Contains("must not be empty", exception.Message);
    }

    [Fact]
    public void MessageRoute_WhenCaptureDoesNotOccupyAWholeSegment_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new MessageRoute(UpdateKind.Message, "/user_{id}"));

        // Assert
        Assert.Contains("does not occupy a whole segment", exception.Message);
    }

    [Fact]
    public void MessageRoute_WhenTemplateIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new MessageRoute(UpdateKind.Message, null!));

        // Assert
        Assert.Equal("text", exception.ParamName);
    }
}
