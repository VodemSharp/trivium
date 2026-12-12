using Microsoft.Extensions.Hosting;

namespace Trivium.Tests.Hosting.TestApplications;

/// <summary>Records <see cref="IHostApplicationLifetime.StopApplication"/> calls so a test can await the request.</summary>
internal sealed class RecordingApplicationLifetime : IHostApplicationLifetime
{
    private readonly TaskCompletionSource<bool> _stopRequested = new(
        TaskCreationOptions.RunContinuationsAsynchronously);

    private int _stopCount;

    internal Task StopRequested => _stopRequested.Task;

    internal int StopCount => Volatile.Read(ref _stopCount);

    public CancellationToken ApplicationStarted => CancellationToken.None;

    public CancellationToken ApplicationStopping => CancellationToken.None;

    public CancellationToken ApplicationStopped => CancellationToken.None;

    public void StopApplication()
    {
        Interlocked.Increment(ref _stopCount);
        _stopRequested.TrySetResult(true);
    }
}
