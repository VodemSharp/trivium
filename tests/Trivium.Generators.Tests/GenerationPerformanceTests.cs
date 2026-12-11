using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis.CSharp;

namespace Trivium.Generators.Tests;

/// <summary>
/// The generator has to stay fast enough for a project with a thousand routes: an IDE runs it on every keystroke and a
/// build runs it once per compilation. The budget is a ceiling, not a benchmark — it sits an order of magnitude above
/// the observed time, so it fails on a pathological regression (an accidental quadratic scan, a semantic model retained
/// in the pipeline) without turning machine noise into a red build.
/// </summary>
public sealed class GenerationPerformanceTests
{
    private static readonly TimeSpan _budget = TimeSpan.FromSeconds(5);

    [Fact]
    public void Generator_WhenThereAreAThousandRoutes_StaysUnderTheBudget()
    {
        // Arrange
        var source = CreateCommands(1_000);
        var compilation = GeneratorTestHost.CreateCompilation(source);
        var driver = CSharpGeneratorDriver.Create(new TriviumGenerator());

        // Act
        var stopwatch = Stopwatch.StartNew();
        var updated = driver.RunGeneratorsAndUpdateCompilation(
            compilation,
            out var output,
            out _,
            TestContext.Current.CancellationToken);

        stopwatch.Stop();

        // Assert
        var run = updated.GetRunResult();

        Assert.Empty(run.Diagnostics);

        using var stream = new MemoryStream();
        var emitted = output.Emit(stream, cancellationToken: TestContext.Current.CancellationToken);

        Assert.True(emitted.Success, string.Join(Environment.NewLine, emitted.Diagnostics));

        var routeTable = run.GeneratedTrees.Single(
            static tree => tree.FilePath.EndsWith("TriviumRouteTable.g.cs", StringComparison.Ordinal));

        var generated = routeTable.ToString();

        Assert.Equal(1_000, CountRoutes(generated));
        Assert.True(
            stopwatch.Elapsed < _budget,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Generating 1,000 routes took {stopwatch.Elapsed}; the budget is {_budget}."));
    }

    private static string CreateCommands(int count)
    {
        var builder = new StringBuilder();

        builder.AppendLine("[BotController]");
        builder.AppendLine("internal static class Handlers");
        builder.AppendLine("{");

        for (var index = 0; index < count; index++)
        {
            var number = index.ToString(CultureInfo.InvariantCulture);
            var attribute = $"    [MessageCommand(\"/command{number}\", Description = \"Command {number}\")]";

            builder.AppendLine(attribute);
            builder.AppendLine(CultureInfo.InvariantCulture, $"    public static Task Command{number}()");
            builder.AppendLine("    {");
            builder.AppendLine("        return Task.CompletedTask;");
            builder.AppendLine("    }");
            builder.AppendLine();
        }

        builder.AppendLine("}");

        return builder.ToString();
    }

    private static int CountRoutes(string generated)
    {
        const string marker = "new global::Trivium.Routing.MessageRoute(";
        var count = 0;

        for (var position = generated.IndexOf(marker, StringComparison.Ordinal);
            position >= 0;
            position = generated.IndexOf(marker, position + marker.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
