namespace Trivium.IntegrationTests;

public sealed class FoundationTests
{
    [Fact]
    public void TestAssembly_IsNamedForTheProject()
    {
        // Arrange
        var name = typeof(FoundationTests).Assembly.GetName().Name;

        // Assert
        Assert.Equal("Trivium.IntegrationTests", name);
    }
}
