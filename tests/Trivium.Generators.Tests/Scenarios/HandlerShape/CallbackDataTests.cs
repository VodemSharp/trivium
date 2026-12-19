using System.Globalization;
using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Tests.Scenarios.HandlerShape;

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

    [Fact]
    public void CallbackData_WhenItDeclaresAPublicField_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial class MenuCallback
            {
                public string? Id;
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback' declares field 'Id'; payload members must be properties",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenTheVersionIsExplicit_IsClean()
    {
        // Arrange
        const string source = """
            [CallbackData(Version = 2)]
            internal sealed partial record MenuCallback(string Id);
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void CallbackData_WhenTheVersionIsInvalid_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData(Version = 0)]
            internal sealed partial record MenuCallback(string Id);
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback' must declare a version of at least 1 (currently 0)",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenAClassHasSerializableMembers_IsClean()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial class MenuCallback
            {
                public string? Id { get; init; }
                public int Page { get; init; }
                public bool Hidden { get; init; }
                public MenuKind Kind { get; init; }
            }

            internal enum MenuKind
            {
                None,
                Settings
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Empty(run.CompilationErrors);
        Assert.Empty(run.Diagnostics);
    }

    [Fact]
    public void CallbackData_WhenItHasNoUsableConstructor_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial class MenuCallback
            {
                public MenuCallback(string id)
                {
                    Id = id;
                }

                public string Id { get; }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback' must declare a primary record constructor or a parameterless constructor",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenAClassMemberIsReadOnly_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial class MenuCallback
            {
                public string Id { get; } = "menu";
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback' declares read-only member 'Id'",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenAMemberTypeIsUnsupported_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial class MenuCallback
            {
                public decimal Price { get; init; }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback' has an unsupported member 'Price' of type 'decimal'",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenARecordDeclaresAMemberOutsideItsConstructor_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial record MenuCallback(string Id)
            {
                public int Page { get; init; }
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback' declares member 'Page' outside the primary constructor",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenItInheritsMembers_Reports0006()
    {
        // Arrange
        const string source = """
            internal class PayloadBase
            {
                public string? Id { get; init; }
            }

            [CallbackData]
            internal sealed partial class MenuCallback : PayloadBase
            {
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback' inherits from 'PayloadBase'",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    [Fact]
    public void CallbackData_WhenItDeclaresNoMembers_Reports0006()
    {
        // Arrange
        const string source = """
            [CallbackData]
            internal sealed partial class MenuCallback
            {
            }
            """;

        // Act
        var run = GeneratorTestHost.Run(source);

        // Assert
        Assert.Equal(
            "Callback data type 'MenuCallback' declares no serializable members",
            Assert.Single(run.Diagnostics).GetMessage(CultureInfo.InvariantCulture));
    }

    private static string GetSpanText(Diagnostic diagnostic)
    {
        var tree = diagnostic.Location.SourceTree
            ?? throw new InvalidOperationException("The diagnostic has no source tree.");

        return tree.GetText().ToString(diagnostic.Location.SourceSpan);
    }
}
