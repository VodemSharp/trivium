using Trivium.Exceptions;

namespace Trivium.Tests.Exceptions;

public sealed class TriviumGuardExceptionTests
{
    [Fact]
    public void TriviumGuardException_DefaultConstructor_CreatesAnEmptyException()
    {
        // Act
        var exception = new TriviumGuardException();

        // Assert
        Assert.IsType<TriviumException>(exception, exactMatch: false);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public void TriviumGuardException_MessageConstructor_KeepsTheMessage()
    {
        // Act
        var exception = new TriviumGuardException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
    }

    [Fact]
    public void TriviumGuardException_InnerExceptionConstructor_KeepsTheInnerException()
    {
        // Arrange
        var inner = new InvalidOperationException("inner");

        // Act
        var exception = new TriviumGuardException("custom", inner);

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
