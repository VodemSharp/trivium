using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Tests.HandlerShape;

public sealed class MixedHandlersTests
{
    [Fact]
    public void HandlerClass_WhenItMixesStaticAndInstanceHandlers_Reports0009()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class Handlers
            {
                [MessageCommand("/start", Description = "Start")]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/stop", Description = "Stop")]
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

        Assert.Equal("TRIVIUM0009", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Handler class 'Handlers' mixes static and instance handlers; make every handler static or every handler an instance method",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));

        Assert.Equal("Start", GetSpanText(diagnostic));
    }

    [Fact]
    public void HandlerClass_WhenTheInstanceHandlerIsDeclaredFirst_ReportsOnIt()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class Handlers
            {
                [MessageCommand("/stop", Description = "Stop")]
                public Task Stop(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/start", Description = "Start")]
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

        Assert.Equal("TRIVIUM0009", diagnostic.Id);
        Assert.Equal("Stop", GetSpanText(diagnostic));
    }

    [Fact]
    public void HandlerClass_WhenEveryHandlerIsStatic_IsClean()
    {
        // Arrange
        const string source = """
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("/start", Description = "Start")]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/stop", Description = "Stop")]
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
            internal sealed class Handlers
            {
                [MessageCommand("/start", Description = "Start")]
                public Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/stop", Description = "Stop")]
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
            internal sealed class MixedHandlers
            {
                [MessageCommand("/start", Description = "Start")]
                public static Task Start(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/stop", Description = "Stop")]
                public Task Stop(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            [BotController]
            internal static class StaticHandlers
            {
                [MessageCommand("/ping", Description = "Ping")]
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

        Assert.Equal("TRIVIUM0009", diagnostic.Id);

        var message = diagnostic.GetMessage(CultureInfo.InvariantCulture);

        Assert.Contains("'MixedHandlers'", message, StringComparison.Ordinal);
        Assert.DoesNotContain("'StaticHandlers'", message, StringComparison.Ordinal);
    }

    [Fact]
    public void HandlerClass_WhenTwoClassesMix_ReportsOncePerClass()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class First
            {
                [MessageCommand("/one", Description = "One")]
                public static Task One(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/two", Description = "Two")]
                public Task Two(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            [BotController]
            internal sealed class Second
            {
                [MessageCommand("/three", Description = "Three")]
                public Task Three(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }

                [MessageCommand("/four", Description = "Four")]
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
        Assert.Equal(["TRIVIUM0009", "TRIVIUM0009"], GeneratorTestHost.GetDiagnosticIds(run));
    }

    private static string GetSpanText(Diagnostic diagnostic)
    {
        var tree = diagnostic.Location.SourceTree
            ?? throw new InvalidOperationException("The diagnostic has no source tree.");

        return tree.GetText().ToString(diagnostic.Location.SourceSpan);
    }
}
