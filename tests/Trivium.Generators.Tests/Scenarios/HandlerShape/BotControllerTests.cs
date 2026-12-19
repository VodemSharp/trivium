using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Tests.Scenarios.HandlerShape;

public sealed class BotControllerTests
{
    [Fact]
    public void Controller_WhenTheClassIsMarked_IsClean()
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
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void Controller_WhenAStaticHandlerClassIsMarked_IsClean()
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
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void Controller_WhenAStaticHandlerClassIsUnmarked_Reports0016()
    {
        // Arrange
        const string source = """
            internal static class SampleController
            {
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

        Assert.Equal("TRIVIUM0016", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Handler class 'SampleController' declares handlers but is not marked [BotController]",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));

        Assert.Equal("Start", GetSpanText(diagnostic));
    }

    [Fact]
    public void Controller_WhenItDeclaresNoHandlers_Reports0016()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class SampleController
            {
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(["TRIVIUM0016"], GeneratorTestHost.GetDiagnosticIds(run));
        Assert.Equal(
            "Handler class 'SampleController' is marked [BotController] but declares no handlers",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Controller_WhenItIsAbstract_Reports0016()
    {
        // Arrange
        const string source = """
            [BotController]
            internal abstract class SampleController
            {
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
        Assert.Equal(["TRIVIUM0016"], GeneratorTestHost.GetDiagnosticIds(run));
        Assert.Equal(
            "Handler class 'SampleController' is marked [BotController] but is abstract",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Controller_WhenItIsGeneric_Reports0016()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class SampleController<T>
            {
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
        Assert.Equal(["TRIVIUM0016"], GeneratorTestHost.GetDiagnosticIds(run));
        Assert.Equal(
            "Handler class 'SampleController<T>' is marked [BotController] but is generic",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Controller_WhenItIsInaccessible_Reports0016Alongside0013()
    {
        // Arrange
        const string source = """
            internal static class Host
            {
                [BotController]
                private sealed class SampleController
                {
                    [MessageCommand("/stop")]
                    [CommandDescription("Stop")]
                    public Task Stop(TriviumContext ctx, CancellationToken ct)
                    {
                        return Task.CompletedTask;
                    }
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(["TRIVIUM0013", "TRIVIUM0016"], GeneratorTestHost.GetDiagnosticIds(run));
        Assert.Equal(
            "Handler class 'Host.SampleController' is marked [BotController] but is not accessible to generated code",
            run.Diagnostics.Single(static diagnostic => diagnostic.Id == "TRIVIUM0016")
                .GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Controller_WhenTheLifetimeIsDeclaredWithoutTheMarker_Reports0016()
    {
        // Arrange
        const string source = """
            [ControllerLifetime(ServiceLifetime.Singleton)]
            internal sealed class SampleController
            {
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(["TRIVIUM0016"], GeneratorTestHost.GetDiagnosticIds(run));
        Assert.Equal(
            "Handler class 'SampleController' declares [ControllerLifetime] but is not marked [BotController]",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Controller_WhenTheLifetimeIsDeclaredOnAnUnmarkedHandlerClass_Reports0016()
    {
        // Arrange
        const string source = """
            [ControllerLifetime(ServiceLifetime.Transient)]
            internal sealed class SampleController
            {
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
        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0016", diagnostic.Id);
        Assert.Equal(
            "Handler class 'SampleController' declares handlers but is not marked [BotController]",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));

        Assert.Equal("Stop", GetSpanText(diagnostic));
    }

    [Fact]
    public void Controller_WhenTheLifetimeIsDeclaredOnAStaticController_Reports0016()
    {
        // Arrange
        const string source = """
            [BotController]
            [ControllerLifetime(ServiceLifetime.Singleton)]
            internal static class SampleController
            {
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
        Assert.Equal(["TRIVIUM0016"], GeneratorTestHost.GetDiagnosticIds(run));
        Assert.Equal(
            "Handler class 'SampleController' declares [ControllerLifetime] but has no instance handlers",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Controller_WhenOnlyOneOfTwoHandlerClassesIsMarked_ReportsTheUnmarkedOne()
    {
        // Arrange
        const string source = """
            [BotController]
            internal sealed class Admin
            {
                [MessageCommand("/ban")]
                [CommandDescription("Ban")]
                public Task Ban(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }

            internal sealed class Shop
            {
                [MessageCommand("/buy")]
                [CommandDescription("Buy")]
                public Task Buy(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0016", diagnostic.Id);
        Assert.Equal(
            "Handler class 'Shop' declares handlers but is not marked [BotController]",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    private static string GetSpanText(Diagnostic diagnostic)
    {
        var tree = diagnostic.Location.SourceTree
            ?? throw new InvalidOperationException("The diagnostic has no source tree.");

        return tree.GetText().ToString(diagnostic.Location.SourceSpan);
    }
}
