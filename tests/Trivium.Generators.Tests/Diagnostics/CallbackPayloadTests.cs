using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Tests.Diagnostics;

public sealed class CallbackPayloadTests
{
    [Fact]
    public void CallbackRoute_WhenThePayloadIsSixtyFourBytes_IsClean()
    {
        // Arrange
        var text = "menu:" + new string('a', 59);
        var source = CreateCallbackHandler(text);

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void CallbackRoute_WhenThePayloadIsSixtyFiveBytes_Reports0007()
    {
        // Arrange
        var text = "menu:" + new string('a', 60);
        var source = CreateCallbackHandler(text);

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);

        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0007", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Warning, diagnostic.Severity);
        Assert.Equal(
            "Route 'Handlers.Menu' has a callback payload of 65 bytes; callback data must fit in 64 bytes",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));

        Assert.Equal($"CallbackQuery(\"{text}\", Description = \"Menu\")", GetSpanText(diagnostic));
    }

    [Fact]
    public void CallbackRoute_WhenThePayloadIsMultiByte_CountsBytesNotCharacters()
    {
        // Arrange
        var text = "menu:" + new string('\u263A', 25);
        var source = CreateCallbackHandler(text);

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);

        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0007", diagnostic.Id);
        Assert.Equal(
            "Route 'Handlers.Menu' has a callback payload of 80 bytes; callback data must fit in 64 bytes",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackRoute_WhenTheTemplateCapturesASegment_IsNotSizedAtBuildTime()
    {
        // Arrange
        var text = "menu:" + new string('a', 70) + ":{id}";
        var source = CreateCallbackHandler(text);

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void MessageRoute_WhenTheTextIsLong_IsClean()
    {
        // Arrange
        var text = "/" + new string('a', 100);
        var source = $$"""
            [BotController]
            internal static class Handlers
            {
                [MessageCommand("{{text}}", Description = "Long")]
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

    private static string CreateCallbackHandler(string text)
    {
        return $$"""
            [BotController]
            internal static class Handlers
            {
                [CallbackQuery("{{text}}", Description = "Menu")]
                public static Task Menu(TriviumContext ctx, CancellationToken ct)
                {
                    return Task.CompletedTask;
                }
            }
            """;
    }

    private static string GetSpanText(Diagnostic diagnostic)
    {
        return diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);
    }
}
