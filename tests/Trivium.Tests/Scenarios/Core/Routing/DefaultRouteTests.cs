using Trivium.Exceptions;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class DefaultRouteTests
{
    [Fact]
    public void DefaultRoute_KeepsTheKind()
    {
        // Act
        var route = new DefaultRoute(UpdateKind.Message);

        // Assert
        Assert.Equal(UpdateKind.Message, route.Kind);
    }

    [Fact]
    public void DefaultRoute_WhenKindIsUnknown_Throws()
    {
        // Act
        var exception = Assert.Throws<TriviumRoutingException>(
            () => new DefaultRoute(UpdateKind.Unknown));

        // Assert
        Assert.Contains("UpdateKind.Unknown", exception.Message);
    }
}
