using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Tests.Scenarios.HandlerShape;

public sealed class MixedHandlersTests
{
    [Fact]
    public void HandlerClass_WhenItMixesStaticAndInstanceHandlers_Reports0008()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/stop")]
                [CommandDescription("Stop")]
                public Task Stop(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);

        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0008", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Handler class 'SampleController' mixes static and instance handlers; make every handler static or every handler an instance method",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));

        Assert.Equal("Start", GetSpanText(diagnostic));
    }

    [Fact]
    public void HandlerClass_WhenTheInstanceHandlerIsDeclaredFirst_ReportsOnIt()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class SampleController
            {
                [MessageCommand("/stop")]
                [CommandDescription("Stop")]
                public Task Stop(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);

        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0008", diagnostic.Id);
        Assert.Equal("Stop", GetSpanText(diagnostic));
    }

    [Fact]
    public void HandlerClass_WhenEveryHandlerIsStatic_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/stop")]
                [CommandDescription("Stop")]
                public static Task Stop(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void HandlerClass_WhenEveryHandlerIsAnInstanceMethod_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class SampleController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/stop")]
                [CommandDescription("Stop")]
                public Task Stop(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void HandlerClass_WhenOnlyOneClassMixes_OnlyThatClassIsReported()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class MixedController
            {
                [MessageCommand("/start")]
                [CommandDescription("Start")]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/stop")]
                [CommandDescription("Stop")]
                public Task Stop(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            [BotController]
            internal static class StaticController
            {
                [MessageCommand("/ping")]
                [CommandDescription("Ping")]
                public static Task Ping(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);

        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0008", diagnostic.Id);

        var message = diagnostic.GetMessage(CultureInfo.InvariantCulture);

        Assert.Contains("'MixedController'", message, StringComparison.Ordinal);
        Assert.DoesNotContain("'StaticController'", message, StringComparison.Ordinal);
    }

    [Fact]
    public void HandlerClass_WhenTwoClassesMix_ReportsOncePerClass()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class First
            {
                [MessageCommand("/one")]
                [CommandDescription("One")]
                public static Task One(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/two")]
                [CommandDescription("Two")]
                public Task Two(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            [BotController]
            internal sealed class Second
            {
                [MessageCommand("/three")]
                [CommandDescription("Three")]
                public Task Three(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/four")]
                [CommandDescription("Four")]
                public static Task Four(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Equal(["TRIVIUM0008", "TRIVIUM0008"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    private static string GetSpanText(Diagnostic diagnostic)
    {
        var tree = diagnostic.Location.SourceTree
            ?? throw new InvalidOperationException("The diagnostic has no source tree.");

        return tree.GetText().ToString(diagnostic.Location.SourceSpan);
    }
}
