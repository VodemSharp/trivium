using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class RouteParametersTests
{
    [Fact]
    public void Names_ExposeTheCaptureNamesInTemplateOrder()
    {
        // Arrange
        var route = new MessageRoute(UpdateKind.Message, "/move {direction} {steps}");
        var matcher = new RouteMatcher(TriviumRouteTable.Create([route]));

        // Act
        var match = matcher.Match(UpdateKind.Message, "/move north 3");

        // Assert
        Assert.NotNull(match);
        Assert.Equal(["direction", "steps"], match.Parameters.Names);
        Assert.Equal(2, match.Parameters.Count);
    }

    [Fact]
    public void TryGet_WhenNameIsNull_Throws()
    {
        // Arrange
        var parameters = RouteParameters.Empty;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => parameters.TryGet(null!, out _));

        // Assert
        Assert.Equal("name", exception.ParamName);
    }
}
