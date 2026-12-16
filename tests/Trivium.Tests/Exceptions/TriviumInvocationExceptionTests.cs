using Trivium.Exceptions;

namespace Trivium.Tests.Exceptions;

public sealed class TriviumInvocationExceptionTests
{
    [Fact]
    public void TriviumInvocationException_DefaultConstructor_CreatesAnEmptyException()
    {
        // Act
        var exception = new TriviumInvocationException();

        // Assert
        Assert.IsAssignableFrom<Exception>(exception);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public void TriviumInvocationException_MessageConstructor_KeepsTheMessage()
    {
        // Act
        var exception = new TriviumInvocationException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
    }

    [Fact]
    public void TriviumInvocationException_InnerExceptionConstructor_KeepsTheInnerException()
    {
        // Arrange
        var inner = new InvalidOperationException("inner");

        // Act
        var exception = new TriviumInvocationException("custom", inner);

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
