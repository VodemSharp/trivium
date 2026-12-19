using Trivium.Routing;

namespace Trivium.Tests.Scenarios.Core.Routing;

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

    [Fact]
    public void InlineQueryRoute_WhenTemplateIsNull_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(() => new InlineQueryRoute(null!));

        // Assert
        Assert.Equal("text", exception.ParamName);
    }
}
