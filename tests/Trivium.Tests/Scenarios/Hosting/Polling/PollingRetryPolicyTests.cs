using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using Trivium.Hosting.Polling;

namespace Trivium.Tests.Scenarios.Hosting.Polling;

public sealed class PollingRetryPolicyTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(4, 8)]
    [InlineData(5, 16)]
    [InlineData(6, 32)]
    [InlineData(7, 60)]
    [InlineData(20, 60)]
    public void GetDelay_GrowsExponentiallyAndCapsAtOneMinute(int failures, int expectedSeconds)
    {
        // Arrange
        var exception = new HttpRequestException("network");

        // Act
        var delay = PollingRetryPolicy.GetDelay(failures, exception, jitter: 0);

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), delay);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(6, 32)]
    [InlineData(7, 60)]
    public void GetDeferredDelay_GrowsExponentiallyAndCapsAtOneMinute(int deferrals, int expectedSeconds)
    {
        // Act
        var delay = PollingRetryPolicy.GetDeferredDelay(deferrals, jitter: 0);

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), delay);
    }

    [Fact]
    public void GetDelay_WhenRateLimited_HonoursRetryAfter()
    {
        // Arrange
        var exception = new ApiRequestException(
            "Too Many Requests: retry after 5",
            429,
            new ResponseParameters
            {
                RetryAfter = 5
            });

        // Act
        var delay = PollingRetryPolicy.GetDelay(1, exception, jitter: 0.9);

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(5), delay);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(409)]
    public void GetDelay_WhenPersistentFailure_HoldsAtTheCap(int errorCode)
    {
        // Arrange
        var exception = new ApiRequestException("failure", errorCode);

        // Act
        var delay = PollingRetryPolicy.GetDelay(1, exception, jitter: 0.9);

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(60), delay);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(409)]
    public void GetNextPersistentFailureCount_WhenPersistent_Increments(int errorCode)
    {
        // Arrange
        var exception = new ApiRequestException("failure", errorCode);

        // Act
        var result = PollingRetryPolicy.GetNextPersistentFailureCount(2, exception);

        // Assert
        Assert.Equal(3, result);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(500)]
    public void GetNextPersistentFailureCount_WhenTransient_Resets(int errorCode)
    {
        // Arrange
        var exception = new ApiRequestException("failure", errorCode);

        // Act
        var result = PollingRetryPolicy.GetNextPersistentFailureCount(2, exception);

        // Assert
        Assert.Equal(0, result);
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(409)]
    public void ShouldOpenCircuit_AfterThreePersistentFailures_ReturnsTrue(int errorCode)
    {
        // Arrange
        var exception = new ApiRequestException("failure", errorCode);

        // Act
        var result = PollingRetryPolicy.ShouldOpenCircuit(PollingRetryPolicy.CircuitBreakerThreshold, exception);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void ShouldOpenCircuit_BeforeTheThreshold_ReturnsFalse()
    {
        // Arrange
        var exception = new ApiRequestException("failure", 401);

        // Act
        var result = PollingRetryPolicy.ShouldOpenCircuit(
            PollingRetryPolicy.CircuitBreakerThreshold - 1,
            exception);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(500)]
    public void ShouldOpenCircuit_WhenTheFailureIsTransient_ReturnsFalse(int errorCode)
    {
        // Arrange
        var exception = new ApiRequestException("failure", errorCode);

        // Act
        var result = PollingRetryPolicy.ShouldOpenCircuit(PollingRetryPolicy.CircuitBreakerThreshold, exception);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void GetDelay_WithJitter_StaysWithinTwentyPercentAndTheCap()
    {
        // Arrange
        var exception = new HttpRequestException("network");

        // Act
        var delay = PollingRetryPolicy.GetDelay(1, exception, jitter: 1);

        // Assert
        Assert.InRange(delay, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1.2));
    }
}
