using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Tests.HandlerShape;

public sealed class CallbackDataTests
{
    [Fact]
    public void CallbackData_WhenTheRecordIsPartial_IsClean()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial record MenuCallback(string Id);
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void CallbackData_WhenTheClassIsNotPartial_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed class MenuCallback
            {
                public string? Id { get; init; }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);

        var diagnostic = Assert.Single(run.Diagnostics);

        Assert.Equal("TRIVIUM0006", diagnostic.Id);
        Assert.Equal(DiagnosticSeverity.Error, diagnostic.Severity);
        Assert.Equal(
            "Callback data type 'MenuCallback' must be declared partial",
            diagnostic.GetMessage(CultureInfo.InvariantCulture));

        Assert.Equal("CallbackData", GetSpanText(diagnostic));
    }

    [Fact]
    public void CallbackData_WhenItIsStatic_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal static partial class MenuCallback
            {
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback' must not be static",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenItIsAbstract_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal abstract partial class MenuCallback
            {
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback' must not be abstract",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenItIsGeneric_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial class MenuCallback<T>
            {
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback<T>' must not be generic",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenItIsInaccessible_Reports0006()
    {
        // Arrange
        const string source = """
            internal static class Host
            {
                [CallbackData]
                private sealed partial class MenuCallback
                {
                }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'Host.MenuCallback' is not accessible to generated code",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenItSpansTwoPartialDeclarations_IsClean()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial class MenuCallback
            {
                public string? Id { get; init; }
            }

            internal sealed partial class MenuCallback
            {
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    private static string GetSpanText(Diagnostic diagnostic)
    {
        return diagnostic.Location.SourceTree!.GetText().ToString(diagnostic.Location.SourceSpan);
    }
}
