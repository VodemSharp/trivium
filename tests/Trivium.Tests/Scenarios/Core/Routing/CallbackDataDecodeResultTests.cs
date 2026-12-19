using Trivium.Routing;

namespace Trivium.Tests.Scenarios.Core.Routing;

public sealed class CallbackDataDecodeResultTests
{
    [Fact]
    public void Result_WhenItSucceeded_CarriesThePayload()
    {
        // Act
        var result = new CallbackDataDecodeResult<MenuCallback>(
            new MenuCallback("42"),
            CallbackDataDecodeFailure.None);

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(CallbackDataDecodeFailure.None, result.Failure);
        Assert.Equal("42", result.Payload?.Id);
    }

    [Fact]
    public void Result_WhenItFailed_CarriesTheReasonAndNoPayload()
    {
        // Act
        var result = new CallbackDataDecodeResult<MenuCallback>(
            null,
            CallbackDataDecodeFailure.UnsupportedVersion);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(CallbackDataDecodeFailure.UnsupportedVersion, result.Failure);
        Assert.Null(result.Payload);
    }

    [Fact]
    public void Result_WhenSuccessHasNoPayload_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentNullException>(
            () => new CallbackDataDecodeResult<MenuCallback>(null, CallbackDataDecodeFailure.None));

        // Assert
        Assert.Equal("payload", exception.ParamName);
    }

    [Fact]
    public void Result_WhenFailureCarriesAPayload_Throws()
    {
        // Act
        var exception = Assert.Throws<ArgumentException>(
            () => new CallbackDataDecodeResult<MenuCallback>(
                new MenuCallback("42"),
                CallbackDataDecodeFailure.Malformed));

        // Assert
        Assert.Equal("payload", exception.ParamName);
    }

    [Fact]
    public void Result_WhenDefaulted_IsAMalformedFailure()
    {
        // Act
        var result = default(CallbackDataDecodeResult<MenuCallback>);

        // Assert
        Assert.False(result.Succeeded);
        Assert.Equal(CallbackDataDecodeFailure.Malformed, result.Failure);
        Assert.Null(result.Payload);
    }

    private sealed record MenuCallback(string Id);
}
