using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Tests.Scenarios.Diagnostics;

public sealed class RoutePayloadTests
{
    private const int MaxPayloadBytes = 64;

    [Fact]
    public void CallbackRoute_WhenThePayloadMatchesTheKernelLimit_IsClean()
    {
        // Arrange
        var text = "menu:" + new string('a', MaxPayloadBytes - 5);
        var source = CreateRouteHandler("CallbackQuery", text);

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void CallbackRoute_WhenThePayloadExceedsTheKernelLimit_Reports0006()
    {
        // Arrange
        const int encodedSize = MaxPayloadBytes + 1;
        var text = "menu:" + new string('a', encodedSize - 5);
        var source = CreateRouteHandler("CallbackQuery", text);

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);

        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0006", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        var size = encodedSize.ToString(CultureInfo.InvariantCulture);

        Assert.Equal(
            "Route 'SampleController.Menu' has a payload of " + size + " bytes; " +
            "callback and widget query data must fit in 64 bytes",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));

        Assert.Equal($"CallbackQuery(\"{text}\")", GetSpanText(diagnostic));
    }

    [Fact]
    public void CallbackRoute_WhenThePayloadIsMultiByte_CountsBytesNotCharacters()
    {
        // Arrange
        var text = "menu:" + new string('\u263A', 25);
        var source = CreateRouteHandler("CallbackQuery", text);

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);

        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0006", diagnostic.Id);
        Assert.Equal(
            "Route 'SampleController.Menu' has a payload of 80 bytes; " +
            "callback and widget query data must fit in 64 bytes",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackRoute_WhenTheTemplateCapturesASegment_IsNotSizedAtBuildTime()
    {
        // Arrange
        var text = "menu:" + new string('a', 70) + ":{id}";
        var source = CreateRouteHandler("CallbackQuery", text);

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Theory]
    [InlineData("WidgetQuery")]
    [InlineData("SharedWidgetQuery")]
    public void WidgetRoute_WhenTheLiteralPayloadExceedsTheLimit_Reports0006(string attribute)
    {
        // Arrange
        var text = "date:" + new string('a', MaxPayloadBytes - 4);
        var source = CreateRouteHandler(attribute, text);

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);

        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0006", diagnostic.Id);
        Assert.Equal(
            "Route 'SampleController.Menu' has a payload of 65 bytes; " +
            "callback and widget query data must fit in 64 bytes",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));

        Assert.Equal($"{attribute}(\"{text}\")", GetSpanText(diagnostic));
    }

    [Fact]
    public void MessageRoute_WhenTheTextIsLong_IsClean()
    {
        // Arrange
        var text = "/" + new string('a', 100);
        var source = $$"""
            [BotController]
            internal static class SampleController
            {
                [MessageCommand("{{text}}")]
                [CommandDescription("Long")]
                public static Task Long(TriviumContext ctx, CancellationToken ct)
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

    private static string CreateRouteHandler(string attribute, string text)
    {
        return $$"""
            [BotController]
            internal static class SampleController
            {
                [{{attribute}}("{{text}}")]
                public static Task Menu(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;
    }

    private static string GetSpanText(Diagnostic diagnostic)
    {
        var tree = diagnostic.Location.SourceTree
            ?? throw new InvalidOperationException("The diagnostic has no source tree.");

        return tree.GetText().ToString(diagnostic.Location.SourceSpan);
    }
}
