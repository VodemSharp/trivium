using Trivium.Exceptions;

namespace Trivium.Tests.Exceptions;

public sealed class MalformedUpdateExceptionTests
{
    [Fact]
    public void MalformedUpdateException_DefaultConstructor_CreatesAnEmptyException()
    {
        // Act
        var exception = new MalformedUpdateException();

        // Assert
        Assert.IsAssignableFrom<Exception>(exception);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public void MalformedUpdateException_MessageConstructor_KeepsTheMessage()
    {
        // Act
        var exception = new MalformedUpdateException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
    }

    [Fact]
    public void MalformedUpdateException_InnerExceptionConstructor_KeepsTheInnerException()
    {
        // Arrange
        var inner = new InvalidOperationException("inner");

        // Act
        var exception = new MalformedUpdateException("custom", inner);

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
