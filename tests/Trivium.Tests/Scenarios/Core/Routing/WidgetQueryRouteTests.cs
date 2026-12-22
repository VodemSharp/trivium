using Trivium.Exceptions;
using Trivium.Routing;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class WidgetQueryRouteTests
{
    [Fact]
    public void WidgetQueryRoute_ReadsParametersFromColonSegments()
    {
        // Act
        var route = new WidgetQueryRoute("date:select:{date}");

        // Assert
        Assert.Equal(["date"], route.Parameters);
        Assert.Equal("date:select:{date}", route.Text);
    }

    [Fact]
    public void WidgetQueryRoute_WhenTemplateHasAnEmptySegment_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new WidgetQueryRoute("date::select"));

        // Assert
        Assert.Contains("empty segment", exception.Message);
    }

    [Fact]
    public void WidgetQueryRoute_WhenCaptureDoesNotOccupyAWholeSegment_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new WidgetQueryRoute("date:select-{date}"));

        // Assert
        Assert.Contains("does not occupy a whole segment", exception.Message);
    }

    [Fact]
    public void WidgetQueryRoute_WhenCaptureNameIsInvalid_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new WidgetQueryRoute("date:{}"));

        // Assert
        Assert.Contains("invalid parameter name", exception.Message);
    }

    [Fact]
    public void WidgetQueryRoute_WhenCaptureIsRepeated_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new WidgetQueryRoute("date:{value}:{value}"));

        // Assert
        Assert.Contains("more than once", exception.Message);
    }

    [Fact]
    public void WidgetQueryRoute_WhenTemplateHasNoLiteralSegment_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new WidgetQueryRoute("{value}"));

        // Assert
        Assert.Contains("at least one literal segment", exception.Message);
    }

    [Fact]
    public void WidgetQueryRoute_WhenTemplateIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new WidgetQueryRoute(null!));

        // Assert
        Assert.Equal("text", exception.ParamName);
    }
}
