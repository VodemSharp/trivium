using Trivium.Exceptions;
using Trivium.Routing;

namespace Trivium.Tests.Exceptions;

public sealed class CallbackDataDecodeExceptionTests
{
    [Fact]
    public void CallbackDataDecodeException_WithPayloadAndFailure_ReportsBoth()
    {
        // Act
        var exception = new CallbackDataDecodeException(typeof(string), CallbackDataDecodeFailure.UnsupportedVersion);

        // Assert
        Assert.Equal(typeof(string), exception.PayloadType);
        Assert.Equal(CallbackDataDecodeFailure.UnsupportedVersion, exception.Failure);
        Assert.Equal(
            "The callback data for 'System.String' could not be decoded (UnsupportedVersion).",
            exception.Message);
    }

    [Fact]
    public void CallbackDataDecodeException_WithoutAFailure_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new CallbackDataDecodeException(typeof(string), CallbackDataDecodeFailure.None));

        // Assert
        Assert.Equal("failure", exception.ParamName);
    }

    [Fact]
    public void CallbackDataDecodeException_WithoutAPayloadType_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new CallbackDataDecodeException(null!, CallbackDataDecodeFailure.Malformed));

        // Assert
        Assert.Equal("payloadType", exception.ParamName);
    }

    [Fact]
    public void CallbackDataDecodeException_WithMessage_KeepsIt()
    {
        // Act
        var exception = new CallbackDataDecodeException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Null(exception.PayloadType);
        Assert.Null(exception.Failure);
    }

    [Fact]
    public void CallbackDataDecodeException_DefaultConstructor_CreatesAnEmptyException()
    {
        // Act
        var exception = new CallbackDataDecodeException();

        // Assert
        Assert.IsAssignableFrom<Exception>(exception);
        Assert.NotEmpty(exception.Message);
    }

    [Fact]
    public void CallbackDataDecodeException_MessageConstructor_KeepsTheMessage()
    {
        // Act
        var exception = new CallbackDataDecodeException("custom");

        // Assert
        Assert.Equal("custom", exception.Message);
    }

    [Fact]
    public void CallbackDataDecodeException_InnerExceptionConstructor_KeepsTheInnerException()
    {
        // Arrange
        var inner = new InvalidOperationException("inner");

        // Act
        var exception = new CallbackDataDecodeException("custom", inner);

        // Assert
        Assert.Equal("custom", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }
}
