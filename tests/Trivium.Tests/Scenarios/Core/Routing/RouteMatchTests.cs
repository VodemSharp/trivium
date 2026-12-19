using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class RouteMatchTests
{
    [Fact]
    public void RouteMatch_WhenRouteIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new RouteMatch(null!, CommandArguments.Empty, RouteParameters.Empty, RouteMatchQuality.Exact));

        // Assert
        Assert.Equal("route", exception.ParamName);
    }

    [Fact]
    public void RouteMatch_WhenArgumentsAreNull_Throws()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");

        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new RouteMatch(route, null!, RouteParameters.Empty, RouteMatchQuality.Exact));

        // Assert
        Assert.Equal("arguments", exception.ParamName);
    }

    [Fact]
    public void RouteMatch_WhenParametersAreNull_Throws()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/start");

        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new RouteMatch(route, CommandArguments.Empty, null!, RouteMatchQuality.Exact));

        // Assert
        Assert.Equal("parameters", exception.ParamName);
    }
}
