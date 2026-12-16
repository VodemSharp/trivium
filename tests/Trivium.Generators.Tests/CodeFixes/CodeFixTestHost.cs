using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Trivium.Generators.CodeFixes;

namespace Trivium.Generators.Tests.CodeFixes;

internal static class CodeFixTestHost
{
    internal static async Task<string> ApplyFixAsync(string source, string diagnosticId)
    {
        using var workspace = new AdhocWorkspace();
        var project = workspace
            .AddProject("CodeFixTests", LanguageNames.CSharp)
            .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
            .AddMetadataReferences(GeneratorTestHost.References);

        var document = project.AddDocument(
            "Sample.cs",
            SourceText.From(GeneratorTestHost.Prelude + "\n\n" + source));

        var compilation = await document.Project.GetCompilationAsync();
        Assert.NotNull(compilation);

        var driver = CSharpGeneratorDriver.Create(new TriviumGenerator());
        var updated = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _);
        var run = updated.GetRunResult();
        var diagnostic = run.Diagnostics.Single(d => d.Id == diagnosticId);

        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            CancellationToken.None);

        var provider = new TriviumGeneratorCodeFixProvider();
        await provider.RegisterCodeFixesAsync(context);

        var operations = await actions[0].GetOperationsAsync(CancellationToken.None);
        var applyChanges = operations.OfType<ApplyChangesOperation>().Single();
        var changedDocument = applyChanges.ChangedSolution.GetDocument(document.Id);
        Assert.NotNull(changedDocument);

        var text = await changedDocument.GetTextAsync();

        return text.ToString();
    }
}
