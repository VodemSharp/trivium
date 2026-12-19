using Microsoft.CodeAnalysis;

namespace Trivium.Analyzers.Tests.Scenarios.MultilineStatementSpacing;

public class MultilineStatementSpacingAnalyzerTests
{
    [Fact]
    public async Task MultilineStatementFollowedByStatement_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            internal static class Sample
            {
                public static void Run()
                {
                    var value = Combine(
                        1,
                        2);
                    Consume(value);
                }

                private static int Combine(int a, int b)
                {
                    return a + b;
                }

                private static void Consume(int value)
                {
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task MultilineStatementFollowedByBlankLine_IsClean()
    {
        // Arrange
        const string source =
            """
            internal static class Sample
            {
                public static void Run()
                {
                    var value = Combine(
                        1,
                        2);

                    Consume(value);
                }

                private static int Combine(int a, int b)
                {
                    return a + b;
                }

                private static void Consume(int value)
                {
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task SingleLineStatements_AreClean()
    {
        // Arrange
        const string source =
            """
            internal static class Sample
            {
                public static void Run()
                {
                    var a = 1;
                    var b = 2;
                    Consume(a + b);
                }

                private static void Consume(int value)
                {
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task MultilineBlockStatementFollowedByStatement_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            internal static class Sample
            {
                public static void Run(bool flag)
                {
                    if (flag)
                    {
                        Consume(1);
                    }
                    Consume(2);
                }

                private static void Consume(int value)
                {
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task MultilineBlockStatementFollowedByBlankLine_IsClean()
    {
        // Arrange
        const string source =
            """
            internal static class Sample
            {
                public static void Run(bool flag)
                {
                    if (flag)
                    {
                        Consume(1);
                    }

                    Consume(2);
                }

                private static void Consume(int value)
                {
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    private static async Task<Diagnostic[]> GetFindingsAsync(string source)
    {
        var diagnostics = await AnalyzerHarness.GetDiagnosticsAsync(source, new MultilineStatementSpacingAnalyzer());
        return [.. diagnostics.Where(diagnostic => diagnostic.Id == MultilineStatementSpacingAnalyzer.DiagnosticId)];
    }
}
