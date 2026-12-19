using Microsoft.CodeAnalysis;

namespace Trivium.Analyzers.Tests.Scenarios.CancellationTokenNaming;

public class CancellationTokenNamingAnalyzerTests
{
    [Fact]
    public async Task Parameter_WhenNotNamedCt_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal static class Sample
            {
                public static void Run(CancellationToken token) { }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task Parameter_WhenNamedCt_IsClean()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal static class Sample
            {
                public static void Run(CancellationToken ct) { }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Theory]
    [InlineData("_")]
    [InlineData("__")]
    [InlineData("___")]
    public async Task Parameter_WhenNamedWithUnderscores_IsClean(string name)
    {
        // Arrange
        var source =
            $$"""
            using System.Threading;

            internal static class Sample
            {
                public static void Run(CancellationToken {{name}}) { }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task Parameters_WhenTwoTokensInScope_AreExempt()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal static class Sample
            {
                public static void Run(CancellationToken first, CancellationToken second) { }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task Field_WhenNotNamedCt_IsIgnored()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal static class Sample
            {
                private static readonly CancellationToken Token = default;
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task Local_WhenNotNamedCt_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal static class Sample
            {
                public static void Run()
                {
                    CancellationToken token = default;
                    _ = token;
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task Local_WhenTwoTokensInScope_AreExempt()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal static class Sample
            {
                public static void Run()
                {
                    CancellationToken first = default;
                    CancellationToken second = default;
                    _ = first;
                    _ = second;
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task NullableParameter_WhenNotNamedCt_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal static class Sample
            {
                public static void Run(CancellationToken? token) { }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task LambdaParameter_WhenNotNamedCt_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            using System;
            using System.Threading;

            internal static class Sample
            {
                public static void Run()
                {
                    Action<CancellationToken> action = token => { };
                    action(default);
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task RecordParameter_WhenNotNamedCt_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal record Sample(CancellationToken token);
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task PrimaryConstructorParameter_WhenNotNamedCt_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal sealed class Sample(CancellationToken token);
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task AnonymousMethodParameter_WhenNotNamedCt_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            using System;
            using System.Threading;

            internal static class Sample
            {
                public static void Run()
                {
                    Action<CancellationToken> action = delegate (CancellationToken token) { };
                    action(default);
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task ParenthesizedLambda_WhenTwoTokensInScope_AreExempt()
    {
        // Arrange
        const string source =
            """
            using System;
            using System.Threading;

            internal static class Sample
            {
                public static void Run()
                {
                    Action<CancellationToken, CancellationToken> action = (first, second) => { };
                    action(default, default);
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task Parameter_WhenMemberAlsoDeclaresLocalToken_IsExempt()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal static class Sample
            {
                public static void Run(CancellationToken ct)
                {
                    CancellationToken token = default;
                    _ = token;
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task NestedLambda_WhenOuterMemberDeclaresToken_IsExempt()
    {
        // Arrange
        const string source =
            """
            using System;
            using System.Threading;

            internal static class Sample
            {
                public static void Run(CancellationToken ct)
                {
                    Action<CancellationToken> action = inner => { };
                    action(default);
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Empty(findings);
    }

    [Fact]
    public async Task NestedLambda_WhenOnlyTokenInMember_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            using System;
            using System.Threading;

            internal static class Sample
            {
                public static void Run()
                {
                    Action<CancellationToken> action = inner => { };
                    action(default);
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task OperatorLocal_WhenNotNamedCt_ReportsDiagnostic()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal readonly struct Sample
            {
                public static Sample operator +(Sample left, Sample right)
                {
                    CancellationToken token = default;
                    _ = token;
                    return left;
                }
            }
            """;

        // Act
        var findings = await GetFindingsAsync(source);

        // Assert
        Assert.Single(findings);
    }

    [Fact]
    public async Task Local_WhenNamedWithUnderscore_IsClean()
    {
        // Arrange
        const string source =
            """
            using System.Threading;

            internal static class Sample
            {
                public static void Run()
                {
                    CancellationToken _ = default;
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
        var diagnostics = await AnalyzerHarness.GetDiagnosticsAsync(source);
        return [.. diagnostics.Where(diagnostic => diagnostic.Id == CancellationTokenNamingAnalyzer.DiagnosticId)];
    }
}
