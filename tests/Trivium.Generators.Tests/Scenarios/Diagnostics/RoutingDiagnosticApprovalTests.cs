using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Tests.Scenarios.Diagnostics;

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
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("One")]
                public static Task First()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/start")]
                [CommandDescription("Two")]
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
            "Route 'SampleController.Second' duplicates route 'SampleController.First' for update kind 'Message'",
            GetMessage(diagnostic));

        Assert.Equal("MessageCommand(\"/start\")", GetSpanText(diagnostic));
    }

    [Fact]
    public void AmbiguousRoutes_ReportTheSecondRoute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/a {x} c")]
                [CommandDescription("One")]
                public static Task First()
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/a b {y}")]
                [CommandDescription("Two")]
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
            "Routes 'SampleController.Second' and 'SampleController.First' can both match a 'Message' update",
            GetMessage(diagnostic));

        Assert.Equal("MessageCommand(\"/a b {y}\")", GetSpanText(diagnostic));
    }

    [Fact]
    public void SecondDefault_ReportsTheSecondRoute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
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
            "Route 'SampleController.Second' is another default route for 'Poll'",
            GetMessage(diagnostic));

        Assert.Equal("Poll", GetSpanText(diagnostic));
    }

    [Fact]
    public void MissingDescription_IsAWarningOnTheAttribute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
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
        Assert.Equal("TRIVIUM0009", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(
            "Route 'SampleController.Start' has no description; add [CommandDescription] or mark it [CommandHidden]",
            GetMessage(diagnostic));

        Assert.Equal("MessageCommand(\"/start\")", GetSpanText(diagnostic));
    }

    [Fact]
    public void InvalidBotName_IsAnErrorOnTheAttribute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [Bot(" ")]
                [MessageCommand("/start")]
                [CommandDescription("Start")]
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
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Handler 'SampleController.Start' is scoped to an invalid bot name ' '",
            GetMessage(diagnostic));

        Assert.Equal("Bot(\" \")", GetSpanText(diagnostic));
    }

    [Fact]
    public void CommandMetadataWithoutATemplate_IsAWarningOnTheAttribute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand()]
                [CommandDescription("Ignored")]
                [CommandOrder(3)]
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
        Assert.Equal("TRIVIUM0016", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(
            "Handler 'SampleController.Start' sets command metadata but has no command template; the metadata is ignored",
            GetMessage(diagnostic));

        Assert.Equal("CommandDescription(\"Ignored\")", GetSpanText(diagnostic));
    }

    [Fact]
    public void InvalidCommandLocalization_IsAnErrorOnTheAttribute()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                [CommandDescription("Starte den Bot", Language = "english")]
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
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Handler 'SampleController.Start' has invalid command metadata: language 'english' must be a two-letter ISO 639-1 code",
            GetMessage(diagnostic));

        Assert.Equal(
            "CommandDescription(\"Starte den Bot\", Language = \"english\")",
            GetSpanText(diagnostic));
    }

    [Fact]
    public void InvalidTemplate_ReportsTheParserReason()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/user {id}-x")]
                [CommandDescription("Lookup")]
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
        Assert.Equal("TRIVIUM0014", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Route 'SampleController.Lookup' has an invalid template: The route template '/user {id}-x' has a " +
            "capture that does not occupy a whole segment.",
            GetMessage(diagnostic));

        Assert.Equal("MessageCommand(\"/user {id}-x\")", GetSpanText(diagnostic));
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
