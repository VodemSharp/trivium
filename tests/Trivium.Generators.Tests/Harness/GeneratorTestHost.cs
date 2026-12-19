using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Trivium.Generators.Tests.Harness;

/// <summary>Runs the generator against a source snippet and returns its diagnostics.</summary>
internal static class GeneratorTestHost
{
    internal const string Prelude = """
        using System.Threading;
        using Microsoft.Extensions.DependencyInjection;
        using System.Threading.Tasks;
        using Telegram.Bot.Types;
        using Telegram.Bot.Types.Enums;
        using Trivium;
        using Trivium.Routing;
        using Trivium.Routing.Attributes;
        using Trivium.Updates;
        """;

    internal static MetadataReference[] References { get; } = CreateReferences();

    internal static GeneratorRun Run(string snippet)
    {
        var compilation = CreateCompilation(snippet);
        var driver = CSharpGeneratorDriver.Create(new TriviumGenerator());
        var updated = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out _);
        var result = updated.GetRunResult();

        var compilationErrors = output.GetDiagnostics()
            .Where(static diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToImmutableArray();

        return new GeneratorRun(result.Diagnostics, compilationErrors, result.GeneratedTrees, output);
    }

    internal static CSharpCompilation CreateCompilation(string snippet)
    {
        var source = Prelude + "\n\n" + snippet;
        var syntaxTree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest));

        return CSharpCompilation.Create(
            "GeneratorTestSource_" + Guid.NewGuid().ToString("N"),
            [syntaxTree],
            References,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                nullableContextOptions: NullableContextOptions.Enable));
    }

    internal static GeneratorDriver CreateTrackingDriver()
    {
        return CSharpGeneratorDriver.Create(
            [new TriviumGenerator().AsSourceGenerator()],
            driverOptions: new GeneratorDriverOptions(
                IncrementalGeneratorOutputKind.None,
                trackIncrementalGeneratorSteps: true));
    }

    /// <summary>Gets the generated file with the given hint name, failing when it was emitted zero or several times.</summary>
    internal static string GetGeneratedSource(GeneratorRun run, string hintName)
    {
        var matches = run.GeneratedTrees
            .Where(tree => tree.FilePath.EndsWith(hintName, StringComparison.Ordinal))
            .ToArray();

        var tree = Assert.Single(matches);

        return tree.ToString();
    }

    internal static string[] GetDiagnosticIds(GeneratorRun run)
    {
        return [.. run.Diagnostics.Select(static diagnostic => diagnostic.Id).Order(StringComparer.Ordinal)];
    }

    private static MetadataReference[] CreateReferences()
    {
        var trusted = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES");
        var paths = trusted is null ? [] : trusted.Split(Path.PathSeparator);

        return [.. paths
            .Where(static path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(static path => MetadataReference.CreateFromFile(path))];
    }
}

/// <summary>The generator diagnostics and the ordinary compilation errors of the test source.</summary>
/// <param name="Diagnostics">The diagnostics the generator reported.</param>
/// <param name="CompilationErrors">The errors the compiler reported for the test source.</param>
internal sealed record GeneratorRun(
    ImmutableArray<Diagnostic> Diagnostics,
    ImmutableArray<Diagnostic> CompilationErrors,
    ImmutableArray<SyntaxTree> GeneratedTrees,
    Compilation Compilation);
