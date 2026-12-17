using System.Collections.Immutable;
using System.Composition;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Formatting;

namespace Trivium.Generators.CodeFixes;

/// <summary>
/// The code fixes the generator can offer for its own diagnostics. Only the unambiguous cases are covered: adding
/// <c>partial</c> to a callback data type and adding a derived <c>[CommandDescription]</c> to a command handler.
/// Removing a used parameter or choosing between static and instance changes intent, so those stay editor suggestions.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(TriviumGeneratorCodeFixProvider))]
[Shared]
public sealed class TriviumGeneratorCodeFixProvider : CodeFixProvider
{
    private const string InvalidCallbackDataId = "TRIVIUM0006";
    private const string MissingDescriptionId = "TRIVIUM0010";
    private const string AddPartialTitle = "Make the callback data type partial";
    private const string AddDescriptionTitle = "Add a description";

    /// <inheritdoc />
    public override ImmutableArray<string> FixableDiagnosticIds => [InvalidCallbackDataId, MissingDescriptionId];

    /// <inheritdoc />
    public override FixAllProvider GetFixAllProvider()
    {
        return WellKnownFixAllProviders.BatchFixer;
    }

    /// <inheritdoc />
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken);
        if (root is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

            if (string.Equals(diagnostic.Id, InvalidCallbackDataId, StringComparison.Ordinal))
            {
                RegisterAddPartial(context, node, diagnostic);
            }
            else if (string.Equals(diagnostic.Id, MissingDescriptionId, StringComparison.Ordinal))
            {
                RegisterAddDescription(context, node, diagnostic);
            }
        }
    }

    private static void RegisterAddPartial(CodeFixContext context, SyntaxNode node, Diagnostic diagnostic)
    {
        if (node.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } type
            || type.Modifiers.Any(SyntaxKind.PartialKeyword)
            || !diagnostic.GetMessage(CultureInfo.InvariantCulture)
                .EndsWith("must be declared partial", StringComparison.Ordinal))
        {
            return;
        }

        context.RegisterCodeFix(
            CodeAction.Create(
                AddPartialTitle,
                ct => AddPartialAsync(context.Document, type, ct),
                equivalenceKey: InvalidCallbackDataId),
            diagnostic);
    }

    private static void RegisterAddDescription(CodeFixContext context, SyntaxNode node, Diagnostic diagnostic)
    {
        if (node.FirstAncestorOrSelf<AttributeSyntax>() is not { } attribute)
        {
            return;
        }

        var description = attribute.FirstAncestorOrSelf<MethodDeclarationSyntax>()?.Identifier.ValueText
                          ?? attribute.FirstAncestorOrSelf<LocalFunctionStatementSyntax>()?.Identifier.ValueText
                          ?? "Command";

        context.RegisterCodeFix(
            CodeAction.Create(
                AddDescriptionTitle,
                ct => AddDescriptionAsync(context.Document, attribute, description, ct),
                equivalenceKey: MissingDescriptionId),
            diagnostic);
    }

    private static async Task<Document> AddPartialAsync(
        Document document,
        TypeDeclarationSyntax type,
        CancellationToken ct)
    {
        var root = await document.GetSyntaxRootAsync(ct);
        if (root is null)
        {
            return document;
        }

        var partial = SyntaxFactory.Token(SyntaxKind.PartialKeyword)
            .WithTrailingTrivia(SyntaxFactory.Space);

        var updated = type.WithModifiers(type.Modifiers.Add(partial));
        var changed = document.WithSyntaxRoot(root.ReplaceNode(type, updated));

        return await Formatter.FormatAsync(changed, cancellationToken: ct);
    }

    private static async Task<Document> AddDescriptionAsync(
        Document document,
        AttributeSyntax attribute,
        string description,
        CancellationToken ct)
    {
        var root = await document.GetSyntaxRootAsync(ct);
        if (root is null)
        {
            return document;
        }

        var descriptionAttribute = SyntaxFactory.Attribute(
            SyntaxFactory.IdentifierName("CommandDescription"),
            SyntaxFactory.AttributeArgumentList(
                SyntaxFactory.SingletonSeparatedList(
                    SyntaxFactory.AttributeArgument(
                        SyntaxFactory.LiteralExpression(
                            SyntaxKind.StringLiteralExpression,
                            SyntaxFactory.Literal(description)
                        )
                    )
                )
            )
        );

        var method = attribute.FirstAncestorOrSelf<MethodDeclarationSyntax>();
        var localFunction = attribute.FirstAncestorOrSelf<LocalFunctionStatementSyntax>();
        SyntaxNode target;
        SyntaxNode updated;

        if (method is not null)
        {
            target = method;
            updated = method.WithAttributeLists(
                method.AttributeLists.Add(CreateAttributeList(method.AttributeLists, descriptionAttribute)));
        }
        else if (localFunction is not null)
        {
            target = localFunction;
            updated = localFunction.WithAttributeLists(
                localFunction.AttributeLists.Add(
                    CreateAttributeList(localFunction.AttributeLists, descriptionAttribute)
                )
            );
        }
        else
        {
            return document;
        }

        var changed = document.WithSyntaxRoot(root.ReplaceNode(target, updated));

        return await Formatter.FormatAsync(changed, cancellationToken: ct);
    }

    private static AttributeListSyntax CreateAttributeList(
        SyntaxList<AttributeListSyntax> existing,
        AttributeSyntax attribute)
    {
        var leadingTrivia = existing.Count > 0
            ? existing[existing.Count - 1].GetLeadingTrivia()
            : SyntaxFactory.TriviaList();

        return SyntaxFactory.AttributeList(SyntaxFactory.SingletonSeparatedList(attribute))
            .WithLeadingTrivia(leadingTrivia);
    }
}
