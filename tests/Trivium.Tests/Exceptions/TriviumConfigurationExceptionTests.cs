using Trivium.Exceptions;

namespace Trivium.Tests.Exceptions;

public sealed class TriviumConfigurationExceptionTests
{
    [Fact]
    public void TriviumConfigurationException_DefaultConstructor_CreatesAnEmptyException()
    {
        // Act
        var exception = new TriviumConfigurationException();

        // Assert
        Assert.IsAssignableFrom<Exception>(exception);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public void TriviumConfigurationException_MessageConstructor_KeepsTheMessage()
    {
        // Act
        var exception = new TriviumConfigurationException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
    }

    [Fact]
    public void TriviumConfigurationException_InnerExceptionConstructor_KeepsTheInnerException()
    {
        // Arrange
        var inner = new InvalidOperationException("inner");

        // Act
        var exception = new TriviumConfigurationException("custom", inner);

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
