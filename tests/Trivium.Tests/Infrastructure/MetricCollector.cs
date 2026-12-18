using System.Diagnostics.Metrics;
using Trivium.Telemetry;

namespace Trivium.Tests.Infrastructure;

/// <summary>Collects measurements from the Trivium meter.</summary>
internal sealed class MetricCollector : IDisposable
{
    private readonly Lock _sync = new();
    private readonly List<CapturedMeasurement> _measurements = [];
    private readonly MeterListener _listener;

    internal IReadOnlyList<CapturedMeasurement> Measurements
    {
        get
        {
            lock (_sync)
            {
                return [.. _measurements];
            }
        }
    }

    internal MetricCollector()
    {
        _listener = new MeterListener
        {
            InstrumentPublished = OnInstrumentPublished
        };

        _listener.SetMeasurementEventCallback<long>(OnLongMeasurement);
        _listener.SetMeasurementEventCallback<double>(OnDoubleMeasurement);
        _listener.Start();
    }

    public void Dispose()
    {
        _listener.Dispose();
    }

    internal IReadOnlyList<CapturedMeasurement> For(string instrumentName)
    {
        return [.. Measurements.Where(measurement => string.Equals(
            measurement.InstrumentName,
            instrumentName,
            StringComparison.Ordinal))];
    }

    private static void OnInstrumentPublished(Instrument instrument, MeterListener listener)
    {
        if (string.Equals(instrument.Meter.Name, TriviumTelemetry.MeterName, StringComparison.Ordinal))
        {
            listener.EnableMeasurementEvents(instrument);
        }
    }

    private void OnLongMeasurement(
        Instrument instrument,
        long measurement,
        ReadOnlySpan<KeyValuePair<string, object?>> tags,
        object? state)
    {
        Record(instrument, measurement, tags);
    }

    private void OnDoubleMeasurement(
        Instrument instrument,
        double measurement,
        ReadOnlySpan<KeyValuePair<string, object?>> tags,
        object? state)
    {
        Record(instrument, measurement, tags);
    }

    private void Record(
        Instrument instrument,
        double measurement,
        ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        var captured = new CapturedMeasurement(
            instrument.Name,
            measurement,
            tags.ToArray());

        lock (_sync)
        {
            _measurements.Add(captured);
        }
    }

    internal sealed class CapturedMeasurement(
        string instrumentName,
        double value,
        IReadOnlyList<KeyValuePair<string, object?>> tags)
    {
        internal string InstrumentName { get; } = instrumentName;
        internal double Value { get; } = value;
        internal IReadOnlyList<KeyValuePair<string, object?>> Tags { get; } = tags;

        internal object? Tag(string key)
        {
            var pair = Tags.FirstOrDefault(pair => string.Equals(pair.Key, key, StringComparison.Ordinal));

            return pair.Value;
        }
    }
}
