using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Trivium.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class HoistedAccessAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "TRIVSTYLE0006";

    private static readonly DiagnosticDescriptor _rule = new(
        DiagnosticId,
        "Hoist access on a call or creation result",
        "Assign '{0}' to a local instead of accessing it inline",
        "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An invocation, object creation or array creation that is immediately dereferenced or indexed is assigned to a local first, so the intermediate value has a name and one evaluation point.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [_rule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(
            Analyze,
            SyntaxKind.SimpleMemberAccessExpression,
            SyntaxKind.ElementAccessExpression,
            SyntaxKind.ConditionalAccessExpression);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        var receiver = context.Node switch
        {
            MemberAccessExpressionSyntax memberAccess => memberAccess.Expression,
            ElementAccessExpressionSyntax elementAccess => elementAccess.Expression,
            ConditionalAccessExpressionSyntax conditionalAccess => conditionalAccess.Expression,
            _ => null
        };

        if (receiver is null)
        {
            return;
        }

        var target = UnwrapParentheses(receiver);

        if (!IsUnnamed(target) || IsNameOf(target) || !IsValueAccess(context, context.Node))
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(_rule, target.GetLocation(), target.ToString()));
    }

    // Only value access is flagged: a method chained onto the result stays fluent, while a property, field, conditional
    // member or index reaches into the result.
    private static bool IsValueAccess(SyntaxNodeAnalysisContext context, SyntaxNode node)
    {
        return node switch
        {
            MemberAccessExpressionSyntax memberAccess => IsPropertyOrField(context, memberAccess.Name),
            ElementAccessExpressionSyntax => true,
            ConditionalAccessExpressionSyntax conditionalAccess => IsConditionalValueAccess(
                context,
                conditionalAccess.WhenNotNull),
            _ => false
        };
    }

    private static bool IsConditionalValueAccess(SyntaxNodeAnalysisContext context, ExpressionSyntax whenNotNull)
    {
        var target = whenNotNull;
        while (target is MemberAccessExpressionSyntax memberAccess)
        {
            target = memberAccess.Expression;
        }

        return target switch
        {
            MemberBindingExpressionSyntax memberBinding => IsPropertyOrField(context, memberBinding.Name),
            ElementBindingExpressionSyntax => true,
            _ => false
        };
    }

    private static bool IsPropertyOrField(SyntaxNodeAnalysisContext context, SimpleNameSyntax name)
    {
        var symbol = context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol;

        return symbol is IPropertySymbol or IFieldSymbol;
    }

    // Invocations, object creation (explicit, implicit and with an initializer) and array creation produce a value with
    // no name; reaching into it hides what the value is and repeats the evaluation point.
    private static bool IsUnnamed(ExpressionSyntax expression)
    {
        return expression is BaseObjectCreationExpressionSyntax
            or ArrayCreationExpressionSyntax
            or ImplicitArrayCreationExpressionSyntax
            or InvocationExpressionSyntax;
    }

    private static ExpressionSyntax UnwrapParentheses(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression;
    }

    // 'nameof' never evaluates its argument, so hoisting there would change what compiles.
    private static bool IsNameOf(ExpressionSyntax expression)
    {
        for (var node = expression.Parent; node is not null; node = node.Parent)
        {
            if (node is InvocationExpressionSyntax invocation)
            {
                return invocation.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" };
            }
        }

        return false;
    }
}
