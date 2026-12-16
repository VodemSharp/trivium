using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Tests.Diagnostics;

/// <summary>
/// Approval tests for the routing diagnostics: severity, exact message and the span the diagnostic points at. The
/// ID-only tests next door catch presence; these catch wording and location drift.
/// </summary>
public sealed class RoutingDiagnosticApprovalTests
{
    [Fact]
    public void DuplicateRoute_ReportsTheSecondRoute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "One")]
                public static Task First()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/start", Description = "Two")]
                public static Task Second()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var diagnostic = Assert.Single(run.Diagnostics);

        // Assert
        Assert.Equal("TRIVIUM0001", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Route 'Handlers.Second' duplicates route 'Handlers.First' for update kind 'Message'",
            GetMessage(diagnostic));

        Assert.Equal("MessageCommand(\"/start\", Description = \"Two\")", GetSpanText(diagnostic));
    }

    [Fact]
    public void AmbiguousRoutes_ReportTheSecondRoute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/a {x} c", Description = "One")]
                public static Task First()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/a b {y}", Description = "Two")]
                public static Task Second()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var diagnostic = Assert.Single(run.Diagnostics);

        // Assert
        Assert.Equal("TRIVIUM0002", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Routes 'Handlers.Second' and 'Handlers.First' can both match a 'Message' update",
            GetMessage(diagnostic));

        Assert.Equal("MessageCommand(\"/a b {y}\", Description = \"Two\")", GetSpanText(diagnostic));
    }

    [Fact]
    public void SecondDefault_ReportsTheSecondRoute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [Poll]
                public static Task First()
                {
                    return Task.CompletedTask;
                }

                [Poll]
                public static Task Second()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var diagnostic = Assert.Single(run.Diagnostics);

        // Assert
        Assert.Equal("TRIVIUM0003", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Route 'Handlers.Second' is another default route for 'Poll'",
            GetMessage(diagnostic));

        Assert.Equal("Poll", GetSpanText(diagnostic));
    }

    [Fact]
    public void MissingDescription_IsAWarningOnTheAttribute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start")]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var diagnostic = Assert.Single(run.Diagnostics);

        // Assert
        Assert.Equal("TRIVIUM0010", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(
            "Route 'Handlers.Start' has no description; add Description or mark it Hidden",
            GetMessage(diagnostic));

        Assert.Equal("MessageCommand(\"/start\")", GetSpanText(diagnostic));
    }

    [Fact]
    public void InvalidBotName_IsAnErrorOnTheAttribute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [Bot(" ")]
                [MessageCommand("/start", Description = "Start")]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var diagnostic = Assert.Single(run.Diagnostics);

        // Assert
        Assert.Equal("TRIVIUM0011", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Handler 'Handlers.Start' is scoped to an invalid bot name ' '",
            GetMessage(diagnostic));

        Assert.Equal("Bot(\" \")", GetSpanText(diagnostic));
    }

    [Fact]
    public void CatalogMetadataWithoutATemplate_IsAWarningOnTheAttribute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand(Description = "Ignored", Order = 3)]
                public static Task Start()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var diagnostic = Assert.Single(run.Diagnostics);

        // Assert
        Assert.Equal("TRIVIUM0017", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(
            "Route 'Handlers.Start' sets command-catalog metadata but has no template; the metadata is ignored",
            GetMessage(diagnostic));

        Assert.Equal("MessageCommand(Description = \"Ignored\", Order = 3)", GetSpanText(diagnostic));
    }

    [Fact]
    public void InvalidTemplate_ReportsTheParserReason()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/user {id}-x", Description = "Lookup")]
                public static Task Lookup()
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);
        var diagnostic = Assert.Single(run.Diagnostics);

        // Assert
        Assert.Equal("TRIVIUM0015", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Route 'Handlers.Lookup' has an invalid template: The route template '/user {id}-x' has a " +
            "capture that does not occupy a whole segment.",
            GetMessage(diagnostic));

        Assert.Equal(
            "MessageCommand(\"/user {id}-x\", Description = \"Lookup\")",
            GetSpanText(diagnostic));
    }

    private static string GetMessage(Diagnostic diagnostic)
    {
        return diagnostic.GetMessage(CultureInfo.InvariantCulture);
    }

    private static string GetSpanText(Diagnostic diagnostic)
    {
        var tree = diagnostic.Location.SourceTree
            ?? throw new InvalidOperationException("The diagnostic has no source tree.");

        return tree.GetText().ToString(diagnostic.Location.SourceSpan);
    }
}
