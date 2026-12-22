using Trivium.Exceptions;
using Trivium.Routing;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class SharedWidgetQueryRouteTests
{
    [Fact]
    public void SharedWidgetQueryRoute_ReadsParametersFromColonSegments()
    {
        // Act
        var route = new SharedWidgetQueryRoute("share:{id}");

        // Assert
        Assert.Equal(["id"], route.Parameters);
        Assert.Equal("share:{id}", route.Text);
    }

    [Fact]
    public void SharedWidgetQueryRoute_WhenTemplateHasAnEmptySegment_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new SharedWidgetQueryRoute("share::open"));

        // Assert
        Assert.Contains("empty segment", exception.Message);
    }

    [Fact]
    public void SharedWidgetQueryRoute_WhenTemplateIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new SharedWidgetQueryRoute(null!));

        // Assert
        Assert.Equal("text", exception.ParamName);
    }
}
