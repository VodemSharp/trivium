namespace Trivium.Sample.Tests;

public sealed class FoundationTests
{
    [Fact]
    public void TestAssembly_IsNamedForTheProject()
    {
        // Arrange
        var assemblyName = typeof(FoundationTests).Assembly.GetName();
        var name = assemblyName.Name;

        // Assert
        Assert.Equal("Trivium.Sample.Tests", name);
    }
}
