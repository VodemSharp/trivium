using Microsoft.CodeAnalysis;

namespace Trivium.Analyzers.Tests.Scenarios.HoistedAwait;

public class HoistedAwaitAnalyzerTests
{
    [Fact]
    public async Task Argument_WhenAwaitedCallInlined_ReportsDiagnostic()
    {
        // Arrange
        const string source = "Consume(await GetAsync());";

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task Argument_WhenAwaitedResultNestedInExpression_ReportsDiagnostic()
    {
        // Arrange
        const string source = "Consume((await GetAsync()) + 1);";

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task Parenthesized_WhenAwaitedResultChained_ReportsDiagnostic()
    {
        // Arrange
        const string source = "var text = (await GetAsync()).ToString();";

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task Assignment_WhenAwaitedCallAssigned_IsClean()
    {
        // Arrange
        const string source =
            """
            var value = await GetAsync();
            Consume(value);
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task Assignment_WhenAwaitedResultSuppressed_IsClean()
    {
        // Arrange
        const string source =
            """
            var value = (await GetAsync())!;
            Consume(value);
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task Statement_WhenAwaitedCallStandalone_IsClean()
    {
        // Arrange
        const string source = "await Task.Delay(1);";

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task Return_WhenAwaitedCallReturned_IsClean()
    {
        // Arrange
        const string source =
            """
            using System.Threading.Tasks;

            internal static class Sample
            {
                public static async Task<int> Run()
                {
                    return await GetAsync();
                }

                private static Task<int> GetAsync() => Task.FromResult(1);
            }
            """;

        // Act
        var diagnostics = await AnalyzerHarness.GetDiagnosticsAsync(source, new HoistedAwaitAnalyzer());

        // Assert
        Assert.Empty(diagnostics.Where(diagnostic => diagnostic.Id == HoistedAwaitAnalyzer.DiagnosticId));
    }

    [Fact]
    public async Task Lambda_WhenAwaitedCallInsideLambda_IsClean()
    {
        // Arrange
        const string source =
            """
            Func<Task<int>> action = async () => await GetAsync();
            _ = action;
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    private static async Task<Diagnostic[]> GetFindingsAsync(string body)
    {
        var source =
            $$"""
            using System;
            using System.Threading.Tasks;

            internal static class Sample
            {
                public static async Task Run()
                {
            {{body}}
                }

                private static Task<int> GetAsync() => Task.FromResult(1);

                private static void Consume(int value) { }
            }
            """;

        var diagnostics = await AnalyzerHarness.GetDiagnosticsAsync(source, new HoistedAwaitAnalyzer());
        return [.. diagnostics.Where(diagnostic => diagnostic.Id == HoistedAwaitAnalyzer.DiagnosticId)];
    }
}
