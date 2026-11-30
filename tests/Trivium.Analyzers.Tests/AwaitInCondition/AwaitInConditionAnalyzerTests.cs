using Microsoft.CodeAnalysis;

namespace Trivium.Analyzers.Tests.AwaitInCondition;

public class AwaitInConditionAnalyzerTests
{
    [Fact]
    public async Task If_WhenAwaitedCallInCondition_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            if (await CheckAsync())
            {
                await Task.Delay(1);
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task If_WhenNegatedAwaitedCallInCondition_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            if (!await CheckAsync())
            {
                await Task.Delay(1);
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task While_WhenAwaitedCallInCondition_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            while (await CheckAsync())
            {
                await Task.Delay(1);
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task Do_WhenAwaitedCallInCondition_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            do
            {
                await Task.Delay(1);
            }
            while (await CheckAsync());
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task For_WhenAwaitedCallInCondition_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            for (var i = 0; await CheckAsync(); i++)
            {
                await Task.Delay(1);
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task Condition_WhenAwaitedCallsNestedInAnArgument_ReportsEachDiagnostic()
    {
        // Arrange
        const string source =
            """
            if (await CheckAsync() && await Task.Run(async () => await CheckAsync()))
            {
                await Task.Delay(1);
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Equal(2, findings.Length);
    }

    [Fact]
    public async Task Assignment_WhenAwaitedCallHoistedAboveTheIf_IsClean()
    {
        // Arrange
        const string source =
            """
            var ready = await CheckAsync();
            if (ready)
            {
                await Task.Delay(1);
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task Body_WhenAwaitedCallInsideTheIfBlock_IsClean()
    {
        // Arrange
        const string source =
            """
            if (Environment.TickCount > 0)
            {
                var ready = await CheckAsync();
                await Task.Delay(ready ? 1 : 2);
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task Initializer_WhenAwaitedCallInTheForInitializer_IsClean()
    {
        // Arrange
        const string source =
            """
            for (var ready = await CheckAsync(); ready; ready = false)
            {
                await Task.Delay(1);
            }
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

                private static Task<bool> CheckAsync() => Task.FromResult(true);
            }
            """;

        var diagnostics = await AnalyzerHarness.GetDiagnosticsAsync(source, new AwaitInConditionAnalyzer());
        return [.. diagnostics.Where(diagnostic => diagnostic.Id == AwaitInConditionAnalyzer.DiagnosticId)];
    }
}
