namespace Trivium.Generators.Tests;

public sealed class FoundationTests
{
    [Fact]
    public void TriviumGenerator_TypeIsAvailable()
    {
        // Arrange
        var type = typeof(TriviumGenerator);

        // Assert
        Assert.Equal("TriviumGenerator", type.Name);
    }
}
