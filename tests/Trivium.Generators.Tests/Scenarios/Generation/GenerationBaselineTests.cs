using System.Globalization;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Trivium.Generators.Tests.Scenarios.Generation;

/// <summary>
/// Tracks the generator's cost across releases. Wall-clock time is not portable between machines or stable enough on a
/// shared CI runner, so this gate measures the bytes the generator allocates for a fixed 1,000-route input. Allocation
/// tracks the work a regression adds (an accidental quadratic scan, a materialized array per route) and is deterministic
/// for a given Roslyn version; the wall-clock ceiling lives in <see cref="GenerationPerformanceTests"/>.
/// </summary>
public sealed class GenerationBaselineTests
{
    private const int RouteCount = 1_000;
    private const int Samples = 3;
    private const double Tolerance = 0.20;
    private const string BaselineFile = "Fixtures/generation-cost.json";

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    [Fact]
    public void GenerationCost_DoesNotRegressAgainstTheBaseline()
    {
        // Arrange
        var baseline = ReadBaseline();
        var source = SyntheticRouteSource.CreateCommands(RouteCount);
        var compilation = GeneratorTestHost.CreateCompilation(source);

        // Warm up the JIT and the compiler's lazy caches.
        _ = MeasureAllocations(compilation);

        // Act
        var lowest = Enumerable.Range(0, Samples)
            .Min(_ => MeasureAllocations(compilation));

        var ceiling = (long)(baseline.AllocatedBytes * (1 + Tolerance));

        // Assert
        Assert.True(
            lowest <= ceiling,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Generating {RouteCount} routes allocated {lowest:N0} bytes; the committed baseline is {baseline.AllocatedBytes:N0} and the 20% ceiling is {ceiling:N0}. Update {BaselineFile} only when the increase is intentional."));
    }

    private static long MeasureAllocations(Compilation compilation)
    {
        var driver = CSharpGeneratorDriver.Create(new TriviumGenerator());
        var before = GC.GetAllocatedBytesForCurrentThread();

        _ = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _);

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }

    private static GenerationCostBaseline ReadBaseline()
    {
        var path = Path.Combine(AppContext.BaseDirectory, BaselineFile);
        var json = File.ReadAllText(path);
        var baseline = JsonSerializer.Deserialize<GenerationCostBaseline>(json, _jsonOptions)
            ?? throw new InvalidOperationException($"The generation baseline at '{path}' is empty.");

        Assert.Equal(RouteCount, baseline.Routes);

        return baseline;
    }

    private sealed record GenerationCostBaseline(int Routes, long AllocatedBytes);
}
