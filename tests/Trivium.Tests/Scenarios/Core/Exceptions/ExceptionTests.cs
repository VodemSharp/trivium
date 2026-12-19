using Trivium.Exceptions;
using Trivium.Routing;

namespace Trivium.Tests.Scenarios.Core.Exceptions;

public sealed class ExceptionTests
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
    public void CallbackDataDecodeException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new CallbackDataDecodeException(),
            static message => new CallbackDataDecodeException(message),
            static (message, inner) => new CallbackDataDecodeException(message, inner));
    }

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
    public void CallbackDataTooLargeException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new CallbackDataTooLargeException(),
            static message => new CallbackDataTooLargeException(message),
            static (message, inner) => new CallbackDataTooLargeException(message, inner));
    }

    [Fact]
    public void MalformedUpdateException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new MalformedUpdateException(),
            static message => new MalformedUpdateException(message),
            static (message, inner) => new MalformedUpdateException(message, inner));
    }

    [Fact]
    public void TriviumConfigurationException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumConfigurationException(),
            static message => new TriviumConfigurationException(message),
            static (message, inner) => new TriviumConfigurationException(message, inner));
    }

    [Fact]
    public void TriviumException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumException(),
            static message => new TriviumException(message),
            static (message, inner) => new TriviumException(message, inner));
    }

    [Fact]
    public void TriviumGuardException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumGuardException(),
            static message => new TriviumGuardException(message),
            static (message, inner) => new TriviumGuardException(message, inner));
    }

    [Fact]
    public void TriviumInvocationException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumInvocationException(),
            static message => new TriviumInvocationException(message),
            static (message, inner) => new TriviumInvocationException(message, inner));
    }

    [Fact]
    public void TriviumRateLimitException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumRateLimitException(),
            static message => new TriviumRateLimitException(message),
            static (message, inner) => new TriviumRateLimitException(message, inner),
            exactType: true);
    }

    [Fact]
    public void TriviumRoutingException_Constructors_BehaveLikeAnException()
    {
        AssertStandardConstructors(
            static () => new TriviumRoutingException(),
            static message => new TriviumRoutingException(message),
            static (message, inner) => new TriviumRoutingException(message, inner));
    }

    private static void AssertStandardConstructors<TException>(
        Func<TException> create,
        Func<string, TException> createWithMessage,
        Func<string, Exception, TException> createWithInner,
        bool exactType = false)
        where TException : Exception
    {
        var exception = create();

        if (exactType)
        {
            Assert.IsType<TException>(exception);
        }
        else
        {
            Assert.IsAssignableFrom<Exception>(exception);
        }

        Assert.NotEmpty(exception.Message);

        var minimal = createWithMessage("custom");

        Assert.Equal("custom", minimal.Message);

        var inner = new InvalidOperationException("inner");
        var withInner = createWithInner("custom", inner);

        Assert.Equal("custom", withInner.Message);
        Assert.Same(inner, withInner.InnerException);
    }
}
