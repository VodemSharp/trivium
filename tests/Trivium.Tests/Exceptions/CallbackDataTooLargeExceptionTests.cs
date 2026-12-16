using Trivium.Exceptions;

namespace Trivium.Tests.Exceptions;

public sealed class CallbackDataTooLargeExceptionTests
{
    [Fact]
    public void CallbackDataTooLargeException_WithEncodedLength_ReportsTheLengthAndTheLimit()
    {
        // Act
        var exception = new CallbackDataTooLargeException(65);

        // Assert
        Assert.Equal(65, exception.EncodedLength);
        Assert.Equal(64, CallbackDataTooLargeException.MaxEncodedBytes);
        Assert.Equal("Callback data is 65 bytes; the maximum is 64 bytes.", exception.Message);
    }

    [Fact]
    public void CallbackDataTooLargeException_WithNegativeLength_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new CallbackDataTooLargeException(-1));

        // Assert
        Assert.Equal("encodedLength", exception.ParamName);
    }

    [Fact]
    public void CallbackDataTooLargeException_WithMessage_KeepsIt()
    {
        // Act
        var exception = new CallbackDataTooLargeException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Equal(0, exception.EncodedLength);
    }

    [Fact]
    public void CallbackDataTooLargeException_DefaultConstructor_CreatesAnEmptyException()
    {
        // Act
        var exception = new CallbackDataTooLargeException();

        // Assert
        Assert.IsAssignableFrom<Exception>(exception);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public void CallbackDataTooLargeException_MessageConstructor_KeepsTheMessage()
    {
        // Act
        var exception = new CallbackDataTooLargeException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
    }

    [Fact]
    public void CallbackDataTooLargeException_InnerExceptionConstructor_KeepsTheInnerException()
    {
        // Arrange
        var inner = new InvalidOperationException("inner");

        // Act
        var exception = new CallbackDataTooLargeException("custom", inner);

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
