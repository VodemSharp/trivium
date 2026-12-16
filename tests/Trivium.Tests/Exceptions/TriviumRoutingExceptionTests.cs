using Trivium.Exceptions;

namespace Trivium.Tests.Exceptions;

public sealed class TriviumRoutingExceptionTests
{
    [Fact]
    public void TriviumRoutingException_DefaultConstructor_CreatesAnEmptyException()
    {
        // Act
        var exception = new TriviumRoutingException();

        // Assert
        Assert.IsAssignableFrom<Exception>(exception);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public void TriviumRoutingException_MessageConstructor_KeepsTheMessage()
    {
        // Act
        var exception = new TriviumRoutingException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
    }

    [Fact]
    public void TriviumRoutingException_InnerExceptionConstructor_KeepsTheInnerException()
    {
        // Arrange
        var inner = new InvalidOperationException("inner");

        // Act
        var exception = new TriviumRoutingException("custom", inner);

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
