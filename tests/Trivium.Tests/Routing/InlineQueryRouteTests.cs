using Trivium.Routing;

namespace Trivium.Tests.Routing;

public sealed class InlineQueryRouteTests
{
    [Fact]
    public void InlineQueryRoute_ReadsParametersFromWhitespaceSegments()
    {
        // Act
        var route = new InlineQueryRoute("search {term}");

        // Assert
        Assert.Equal("search {term}", route.Text);
        Assert.Equal(["term"], route.Parameters);
    }
}
