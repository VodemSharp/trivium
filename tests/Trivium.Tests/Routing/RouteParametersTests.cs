using Trivium.Routing;

namespace Trivium.Tests.Routing;

public sealed class RouteParametersTests
{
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
