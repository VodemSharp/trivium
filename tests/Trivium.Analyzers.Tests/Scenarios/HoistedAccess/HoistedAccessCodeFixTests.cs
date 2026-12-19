using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Trivium.Analyzers.CodeFixes;

namespace Trivium.Analyzers.Tests.Scenarios.HoistedAccess;

public sealed class HoistedAccessCodeFixTests
{
    [Fact]
    public async Task CodeFix_WhenMemberAccessOnInvocation_HoistsToLocal()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return Factory.Create().Value;");

        // Act
        var fixedSource = await ApplyFixAsync(source);

        // Assert
        Assert.Contains("var result = Factory.Create();", fixedSource);
        Assert.Contains("return result.Value;", fixedSource);
    }

    [Fact]
    public async Task CodeFix_WhenElementAccessOnCreation_HoistsToLocal()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return new[] { 1 }[0];");

        // Act
        var fixedSource = await ApplyFixAsync(source);

        // Assert
        Assert.Contains("var result = new[] { 1 };", fixedSource);
        Assert.Contains("return result[0];", fixedSource);
    }

    [Fact]
    public async Task CodeFix_WhenParenthesized_HoistsToLocal()
    {
        // Arrange
        var source = HoistedAccessSource.Create("return ((Factory.Create())).Value;");

        // Act
        var fixedSource = await ApplyFixAsync(source);

        // Assert
        Assert.Contains("var result = Factory.Create();", fixedSource);
        Assert.Contains("return result.Value;", fixedSource);
    }

    private static async Task<string> ApplyFixAsync(string source)
    {
        using var workspace = new AdhocWorkspace();
        var project = workspace
            .AddProject("CodeFixTests", LanguageNames.CSharp)
            .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .AddMetadataReferences(AnalyzerHarness.References);

        var document = project.AddDocument("Sample.cs", SourceText.From(source));
        var compilation = await document.Project.GetCompilationAsync();
        Assert.NotNull(compilation);

        var diagnostics = await compilation
            .WithAnalyzers([new HoistedAccessAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();
        var diagnostic = diagnostics.Single(d => d.Id == HoistedAccessAnalyzer.DiagnosticId);

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        var provider = new HoistedAccessCodeFixProvider();
        await provider.RegisterCodeFixesAsync(context);

        var operations = await actions[0].GetOperationsAsync(CancellationToken.None);
        var changedDocument = operations
            .OfType<ApplyChangesOperation>()
            .Single()
            .ChangedSolution
            .GetDocument(document.Id);
        Assert.NotNull(changedDocument);

        var text = await changedDocument.GetTextAsync();
        return text.ToString();
    }
}
