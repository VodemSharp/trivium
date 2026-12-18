using System.Diagnostics;
using Trivium.Telemetry;

namespace Trivium.Tests.Infrastructure;

/// <summary>Collects stopped activities from the Trivium activity source.</summary>
internal sealed class ActivityCollector : IDisposable
{
    private readonly Lock _sync = new();
    private readonly List<Activity> _activities = [];
    private readonly ActivityListener _listener;

    internal IReadOnlyList<Activity> Activities
    {
        get
        {
            lock (_sync)
            {
                return [.. _activities];
            }
        }
    }

    internal ActivityCollector()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = static source => string.Equals(
                source.Name,
                TriviumTelemetry.ActivitySourceName,
                StringComparison.Ordinal),
            Sample = SampleActivity,
            SampleUsingParentId = SampleUsingParentId,
            ActivityStopped = OnActivityStopped
        };

        ActivitySource.AddActivityListener(_listener);
    }

    public void Dispose()
    {
        _listener.Dispose();
    }

    private static ActivitySamplingResult SampleActivity(ref ActivityCreationOptions<ActivityContext> _)
    {
        return ActivitySamplingResult.AllDataAndRecorded;
    }

    private static ActivitySamplingResult SampleUsingParentId(ref ActivityCreationOptions<string> _)
    {
        return ActivitySamplingResult.AllDataAndRecorded;
    }

    private void OnActivityStopped(Activity activity)
    {
        lock (_sync)
        {
            _activities.Add(activity);
        }
    }
}
