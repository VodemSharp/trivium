using Microsoft.Extensions.DependencyInjection;
using Trivium.Routing.Attributes;

namespace Trivium.Tests.Routing.Attributes;

public sealed class ControllerLifetimeAttributeTests
{
    [Fact]
    public void ControllerLifetimeAttribute_CarriesTheLifetime()
    {
        // Act
        var attribute = new ControllerLifetimeAttribute(ServiceLifetime.Singleton);

        // Assert
        Assert.Equal(ServiceLifetime.Singleton, attribute.Lifetime);
    }
}
