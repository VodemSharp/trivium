using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>
/// Builds the controller model from a class carrying <c>[BotController]</c> or <c>[ControllerLifetime]</c>, without
/// retaining any Roslyn symbol.
/// </summary>
internal static class ControllerModelFactory
{
    internal const string BotControllerAttribute = "Trivium.Routing.Attributes.BotControllerAttribute";
    internal const string ControllerLifetimeAttribute = "Trivium.Routing.Attributes.ControllerLifetimeAttribute";

    internal static ControllerDeclaration? Create(GeneratorSyntaxContext context, CancellationToken ct)
    {
        var symbol = context.SemanticModel.GetDeclaredSymbol(context.Node, ct);

        if (symbol is not INamedTypeSymbol { TypeKind: TypeKind.Class } type)
        {
            return null;
        }

        var marker = FindAttribute(type, BotControllerAttribute);
        var lifetimeAttribute = FindAttribute(type, ControllerLifetimeAttribute);

        if (marker is null && lifetimeAttribute is null)
        {
            return null;
        }

        return new ControllerDeclaration(
            type.ToDisplayString(),
            marker is not null,
            lifetimeAttribute is null ? null : ReadLifetime(lifetimeAttribute),
            GetDefect(type),
            GetLocation(marker, type, ct),
            GetLocation(lifetimeAttribute, type, ct));
    }

    private static AttributeData? FindAttribute(INamedTypeSymbol type, string metadataName)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass is { } attributeClass
                && string.Equals(attributeClass.ToDisplayString(), metadataName, StringComparison.Ordinal))
            {
                return attribute;
            }
        }

        return null;
    }

    private static Location? GetLocation(AttributeData? attribute, INamedTypeSymbol type, CancellationToken ct)
    {
        if (attribute is null)
        {
            return null;
        }

        return attribute.ApplicationSyntaxReference is { } reference
            ? reference.GetSyntax(ct).GetLocation()
            : type.Locations[0];
    }

    private static ServiceLifetime ReadLifetime(AttributeData attribute)
    {
        if (attribute.ConstructorArguments.Length != 1)
        {
            return ServiceLifetime.Scoped;
        }

        var argument = attribute.ConstructorArguments[0];

        return argument.Value is int value && Enum.IsDefined(typeof(ServiceLifetime), value)
            ? (ServiceLifetime)value
            : ServiceLifetime.Scoped;
    }

    private static ControllerDefect GetDefect(INamedTypeSymbol type)
    {
        if (type.IsAbstract)
        {
            return ControllerDefect.Abstract;
        }

        if (type.Arity > 0)
        {
            return ControllerDefect.Generic;
        }

        return HandlerModelFactory.IsAccessible(type) ? ControllerDefect.None : ControllerDefect.Inaccessible;
    }
}
