using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Trivium.Generators.Tests.Scenarios.Generation;

/// <summary>
/// Guards the generator's incremental contract: editing code that declares no handlers must not re-run the handler
/// pipeline, while adding one must.
/// </summary>
public sealed class IncrementalCacheTests
{
    private const string StartHandler = """
        [BotController]
        internal static class SampleController
        {
            [MessageCommand("/start")]
            [CommandDescription("Start")]
            public static Task Start()
            {
                return Task.CompletedTask;
            }
        }
        """;

    private const string HelpHandler = """
        [BotController]
        internal static class MoreController
        {
            [MessageCommand("/help")]
            [CommandDescription("Help")]
            public static Task Help()
            {
                return Task.CompletedTask;
            }
        }
        """;

    [Fact]
    public void UnrelatedFile_DoesNotRerunThePipeline()
    {
        // Arrange
        var driver = GeneratorTestHost.CreateTrackingDriver();
        var compilation = GeneratorTestHost.CreateCompilation(StartHandler);

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);

        var unrelated = CSharpSyntaxTree.ParseText(
            "internal sealed class Unrelated;",
            new CSharpParseOptions(LanguageVersion.Latest),
            "Unrelated.cs",
            cancellationToken: TestContext.Current.CancellationToken);

        // Act
        driver = driver.RunGenerators(compilation.AddSyntaxTrees(unrelated), TestContext.Current.CancellationToken);

        // Assert
        var reasons = GetStepReasons(driver);

        Assert.NotEmpty(reasons);
        Assert.All(
            reasons,
            reason => Assert.True(
                reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged,
                $"A step re-ran for unrelated code: {reason}"));
    }

    [Fact]
    public void NewHandler_RerunsThePipeline()
    {
        // Arrange
        var driver = GeneratorTestHost.CreateTrackingDriver();
        var compilation = GeneratorTestHost.CreateCompilation(StartHandler);

        driver = driver.RunGenerators(compilation, TestContext.Current.CancellationToken);

        var added = GeneratorTestHost.CreateCompilation(HelpHandler);

        // Act
        driver = driver.RunGenerators(
            compilation.AddSyntaxTrees(added.SyntaxTrees),
            TestContext.Current.CancellationToken);

        // Assert
        var reasons = GetStepReasons(driver);

        Assert.Contains(
            reasons,
            static reason => reason is IncrementalStepRunReason.New or IncrementalStepRunReason.Modified);
    }

    private static IncrementalStepRunReason[] GetStepReasons(GeneratorDriver driver)
    {
        var run = driver.GetRunResult();
        var steps = run.Results
            .SelectMany(static result => result.TrackedOutputSteps)
            .SelectMany(static step => step.Value)
            .SelectMany(static step => step.Outputs);

        return [.. steps.Select(static output => output.Reason)];
    }
}
