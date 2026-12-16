using Trivium.Exceptions;

namespace Trivium.Tests.Exceptions;

public sealed class TriviumExceptionTests
{
    [Fact]
    public void TriviumException_DefaultConstructor_CreatesAnEmptyException()
    {
        // Act
        var exception = new TriviumException();

        // Assert
        Assert.IsType<TriviumException>(exception, exactMatch: false);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public void TriviumException_MessageConstructor_KeepsTheMessage()
    {
        // Act
        var exception = new TriviumException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
    }

    [Fact]
    public void TriviumException_InnerExceptionConstructor_KeepsTheInnerException()
    {
        // Arrange
        var inner = new InvalidOperationException("inner");

        // Act
        var exception = new TriviumException("custom", inner);

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
