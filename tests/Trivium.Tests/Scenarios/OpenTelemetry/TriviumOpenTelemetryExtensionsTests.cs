using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Trivium.OpenTelemetry;

namespace Trivium.Tests.Scenarios.OpenTelemetry;

public sealed class TriviumOpenTelemetryExtensionsTests
{
    [Fact]
    public void WithTriviumInstrumentation_ReturnsTheSameBuilderAndRegistersProviders()
    {
        // Arrange
        var services = new ServiceCollection();
        var builder = services.AddOpenTelemetry();

        // Act
        var returned = builder.WithTriviumInstrumentation();

        using var provider = services.BuildServiceProvider();
        var tracerProvider = provider.GetService<TracerProvider>();
        var meterProvider = provider.GetService<MeterProvider>();

        // Assert
        Assert.Same(builder, returned);
        Assert.NotNull(tracerProvider);
        Assert.NotNull(meterProvider);
    }

    [Fact]
    public void WithTriviumInstrumentation_WhenTheBuilderIsNull_Throws()
    {
        // Arrange
        IOpenTelemetryBuilder builder = null!;

        // Act
        var exception = Assert.Throws<ArgumentNullException>(builder.WithTriviumInstrumentation);

        // Assert
        Assert.Equal("builder", exception.ParamName);
    }
}
