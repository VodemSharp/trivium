using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Trivium.Generators.Handlers;

/// <summary>
/// Builds the callback-data model from a class or record marked <c>[CallbackData]</c>, without retaining any Roslyn
/// symbol.
/// </summary>
internal static class CallbackDataModelFactory
{
    internal static CallbackDataDeclaration? Create(GeneratorSyntaxContext context, CancellationToken ct)
    {
        var symbol = context.SemanticModel.GetDeclaredSymbol(context.Node, ct);

        if (symbol is not INamedTypeSymbol { TypeKind: TypeKind.Class } type)
        {
            return null;
        }

        var attribute = FindAttribute(type);
        if (attribute is null)
        {
            return null;
        }

        var location = attribute.ApplicationSyntaxReference is { } reference
            ? reference.GetSyntax(ct).GetLocation()
            : type.Locations[0];

        return new CallbackDataDeclaration(type.ToDisplayString(), GetDefect(type, ct), location);
    }

    private static AttributeData? FindAttribute(INamedTypeSymbol type)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass is { } attributeClass
                && string.Equals(
                    attributeClass.ToDisplayString(),
                    HandlerModelFactory.CallbackDataAttribute,
                    StringComparison.Ordinal))
            {
                return attribute;
            }
        }

        return null;
    }

    private static CallbackDataDefect GetDefect(INamedTypeSymbol type, CancellationToken ct)
    {
        if (!IsPartial(type, ct))
        {
            return CallbackDataDefect.NotPartial;
        }

        if (type.IsStatic)
        {
            return CallbackDataDefect.Static;
        }

        if (type.IsAbstract)
        {
            return CallbackDataDefect.Abstract;
        }

        if (type.Arity > 0)
        {
            return CallbackDataDefect.Generic;
        }

        return HandlerModelFactory.IsAccessible(type) ? CallbackDataDefect.None : CallbackDataDefect.Inaccessible;
    }

    private static bool IsPartial(INamedTypeSymbol type, CancellationToken ct)
    {
        if (type.DeclaringSyntaxReferences.Length == 0)
        {
            return false;
        }

        foreach (var reference in type.DeclaringSyntaxReferences)
        {
            if (reference.GetSyntax(ct) is not TypeDeclarationSyntax { Modifiers: var modifiers }
                || !modifiers.Any(SyntaxKind.PartialKeyword))
            {
                return false;
            }
        }

        return true;
    }
}
