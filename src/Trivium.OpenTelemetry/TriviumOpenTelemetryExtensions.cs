using OpenTelemetry;
using Trivium.Telemetry;

namespace Trivium.OpenTelemetry;

/// <summary>Registers Trivium's activity source and meter with an OpenTelemetry builder.</summary>
public static class TriviumOpenTelemetryExtensions
{
    extension(IOpenTelemetryBuilder builder)
    {
        /// <summary>
        /// Adds the <c>Trivium</c> activity source and meter to the OpenTelemetry pipeline. Exporters remain the host's
        /// choice; call this once after <c>AddOpenTelemetry()</c>.
        /// </summary>
        /// <returns>The same builder for chaining.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the builder is <see langword="null"/>.</exception>
        public IOpenTelemetryBuilder WithTriviumInstrumentation()
        {
            ArgumentNullException.ThrowIfNull(builder);

            builder.WithTracing(static tracing => tracing.AddSource(TriviumTelemetry.ActivitySourceName));
            builder.WithMetrics(static metrics => metrics.AddMeter(TriviumTelemetry.MeterName));

            return builder;
        }
    }
}
