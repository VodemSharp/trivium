using Trivium.Exceptions;

namespace Trivium.Tests.Exceptions;

public sealed class TriviumRateLimitExceptionTests
{
    [Fact]
    public void TriviumRateLimitException_DefaultConstructor_CreatesAnEmptyException()
    {
        // Act
        var exception = new TriviumRateLimitException();

        // Assert
        Assert.IsType<TriviumRateLimitException>(exception);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public void TriviumRateLimitException_MessageConstructor_KeepsTheMessage()
    {
        // Act
        var exception = new TriviumRateLimitException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
    }

    [Fact]
    public void TriviumRateLimitException_InnerExceptionConstructor_KeepsTheInnerException()
    {
        // Arrange
        var inner = new InvalidOperationException("inner");

        // Act
        var exception = new TriviumRateLimitException("custom", inner);

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
