using Trivium.Exceptions;
using Trivium.Routing;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class CallbackQueryRouteTests
{
    [Fact]
    public void CallbackQueryRoute_ReadsParametersFromColonSegments()
    {
        // Act
        var route = new CallbackQueryRoute("menu:{section}:{action}");

        // Assert
        Assert.Equal(["section", "action"], route.Parameters);
    }

    [Fact]
    public void CallbackQueryRoute_WhenTemplateHasAnEmptySegment_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new CallbackQueryRoute("menu::settings"));

        // Assert
        Assert.Contains("empty segment", exception.Message);
    }

    [Fact]
    public void CallbackQueryRoute_WhenCaptureDoesNotOccupyAWholeSegment_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new CallbackQueryRoute("menu:item-{id}"));

        // Assert
        Assert.Contains("does not occupy a whole segment", exception.Message);
    }

    [Fact]
    public void CallbackQueryRoute_WhenCaptureNameIsInvalid_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new CallbackQueryRoute("menu:{}"));

        // Assert
        Assert.Contains("invalid parameter name", exception.Message);
    }

    [Fact]
    public void CallbackQueryRoute_WhenCaptureIsRepeated_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new CallbackQueryRoute("menu:{section}:{section}"));

        // Assert
        Assert.Contains("more than once", exception.Message);
    }

    [Fact]
    public void CallbackQueryRoute_WhenTemplateHasNoLiteralSegment_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new CallbackQueryRoute("{section}"));

        // Assert
        Assert.Contains("at least one literal segment", exception.Message);
    }

    [Fact]
    public void CallbackQueryRoute_WhenTemplateIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new CallbackQueryRoute(null!));

        // Assert
        Assert.Equal("text", exception.ParamName);
    }
}
