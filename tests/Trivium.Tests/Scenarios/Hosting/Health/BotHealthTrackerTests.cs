using Trivium.Hosting.Health;

namespace Trivium.Tests.Scenarios.Hosting.Health;

public sealed class BotHealthTrackerTests
{
    private static readonly DateTimeOffset _now = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Get_WhenNoStateWasRecorded_ReturnsDefault()
    {
        // Arrange
        var tracker = new BotHealthTracker();

        // Act
        var state = tracker.Get("support");

        // Assert
        Assert.False(state.IsRunning);
        Assert.Null(state.LastSuccessAt);
        Assert.Equal(0, state.ConsecutiveFailures);
    }

    [Fact]
    public void StartedAndStopped_ToggleRunning()
    {
        // Arrange
        var tracker = new BotHealthTracker();

        // Act
        tracker.Started("support");

        // Assert
        var started = tracker.Get("support");

        Assert.True(started.IsRunning);

        // Act
        tracker.Stopped("support");

        // Assert
        var stopped = tracker.Get("support");

        Assert.False(stopped.IsRunning);
    }

    [Fact]
    public void Succeeded_RecordsTheTimestampAndClearsFailures()
    {
        // Arrange
        var tracker = new BotHealthTracker();
        tracker.Failed("support", _now, "boom");

        // Act
        tracker.Succeeded("support", _now.AddSeconds(1));

        // Assert
        var state = tracker.Get("support");

        Assert.True(state.IsRunning);
        Assert.Equal(0, state.ConsecutiveFailures);
        Assert.Equal(_now.AddSeconds(1), state.LastSuccessAt);
        Assert.Equal("boom", state.LastError);
    }

    [Fact]
    public void Failed_IncrementsFailuresAndRecordsTheError()
    {
        // Arrange
        var tracker = new BotHealthTracker();

        // Act
        tracker.Failed("support", _now, "first");
        tracker.Failed("support", _now.AddSeconds(1), "second");

        // Assert
        var state = tracker.Get("support");

        Assert.Equal(2, state.ConsecutiveFailures);
        Assert.Equal("second", state.LastError);
        Assert.Equal(_now.AddSeconds(1), state.LastFailureAt);
    }

    [Fact]
    public void Snapshot_IsACopy()
    {
        // Arrange
        var tracker = new BotHealthTracker();
        tracker.Started("support");
        var snapshot = tracker.Snapshot();

        // Act
        tracker.Stopped("support");

        // Assert
        var snapshotState = snapshot["support"];
        var currentState = tracker.Get("support");

        Assert.True(snapshotState.IsRunning);
        Assert.False(currentState.IsRunning);
    }
}
