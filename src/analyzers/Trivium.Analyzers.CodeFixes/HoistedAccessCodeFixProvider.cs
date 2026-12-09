using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Formatting;

namespace Trivium.Analyzers.CodeFixes;

[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(HoistedAccessCodeFixProvider))]
[Shared]
public sealed class HoistedAccessCodeFixProvider : CodeFixProvider
{
    private const string PreferredName = "result";

    public override ImmutableArray<string> FixableDiagnosticIds => [HoistedAccessAnalyzer.DiagnosticId];

    public override FixAllProvider GetFixAllProvider()
    {
        return WellKnownFixAllProviders.BatchFixer;
    }

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        if (root is null)
        {
            return;
        }

        var diagnostic = context.Diagnostics[0];
        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

        if (node.AncestorsAndSelf().OfType<ExpressionSyntax>().FirstOrDefault(IsUnnamed) is not { } target
            || target.AncestorsAndSelf().OfType<StatementSyntax>().FirstOrDefault() is not { } statement)
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                "Hoist the result to a local",
                ct => HoistAsync(context.Document, target, statement, ct),
                equivalenceKey: HoistedAccessAnalyzer.DiagnosticId),
            diagnostic);
    }

    private static async Task<Document> HoistAsync(
        Document document,
        ExpressionSyntax target,
        StatementSyntax statement,
        CancellationToken ct)
    {
        var editor = await DocumentEditor.CreateAsync(document, ct);
        var name = CreateLocalName(statement);
        var declaration = editor.Generator.LocalDeclarationStatement(
            editor.Generator.IdentifierName("var"),
            name,
            target.WithoutTrivia());

        editor.InsertBefore(statement, declaration);

        var replaced = target;

        while (replaced.Parent is ParenthesizedExpressionSyntax parenthesized)
        {
            replaced = parenthesized;
        }

        editor.ReplaceNode(replaced, editor.Generator.IdentifierName(name));

        return await Formatter.FormatAsync(editor.GetChangedDocument(), cancellationToken: ct);
    }

    private static bool IsUnnamed(ExpressionSyntax expression)
    {
        return expression is BaseObjectCreationExpressionSyntax
            or ArrayCreationExpressionSyntax
            or ImplicitArrayCreationExpressionSyntax
            or InvocationExpressionSyntax;
    }

    private static string CreateLocalName(SyntaxNode statement)
    {
        var block = statement.Ancestors().OfType<BlockSyntax>().FirstOrDefault();
        var used = new HashSet<string>();

        if (block is not null)
        {
            used.UnionWith(block
                .DescendantTokens()
                .Where(token => token.IsKind(SyntaxKind.IdentifierToken))
                .Select(token => token.ValueText));
        }

        var name = PreferredName;
        var suffix = 1;

        while (used.Contains(name))
        {
            name = PreferredName + suffix++;
        }

        return name;
    }
}
