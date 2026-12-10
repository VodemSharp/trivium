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
    internal const string VersionName = "Version";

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

        var version = ReadVersion(attribute);
        var defect = GetDefect(type, ct, version, out var detail);

        return new CallbackDataDeclaration(type.ToDisplayString(), defect, detail, version, location);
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

    private static int ReadVersion(AttributeData attribute)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (string.Equals(argument.Key, VersionName, StringComparison.Ordinal)
                && argument.Value.Value is int version)
            {
                return version;
            }
        }

        return 1;
    }

    private static CallbackDataDefect GetDefect(
        INamedTypeSymbol type,
        CancellationToken ct,
        int version,
        out string? detail)
    {
        detail = null;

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

        if (!HandlerModelFactory.IsAccessible(type))
        {
            return CallbackDataDefect.Inaccessible;
        }

        if (version < 1)
        {
            return CallbackDataDefect.InvalidVersion;
        }

        if (type.BaseType is { SpecialType: not SpecialType.System_Object } baseType)
        {
            detail = $"inherits from '{baseType.ToDisplayString()}'";

            return CallbackDataDefect.UnsupportedMember;
        }

        var field = type.GetMembers()
            .OfType<IFieldSymbol>()
            .FirstOrDefault(static member => member is
            {
                IsStatic: false,
                IsImplicitlyDeclared: false,
                DeclaredAccessibility: Accessibility.Public
            });

        if (field is not null)
        {
            detail = $"declares field '{field.Name}'; payload members must be properties";

            return CallbackDataDefect.UnsupportedMember;
        }

        var properties = type.GetMembers()
            .OfType<IPropertySymbol>()
            .Where(static property
                => !property.IsStatic
                   && property.Parameters.Length == 0
                   && property.DeclaredAccessibility == Accessibility.Public)
            .ToArray();
        var constructor = FindPrimaryConstructor(type);

        return constructor is null
            ? ValidateClass(type, properties, out detail)
            : ValidateRecord(constructor, properties, out detail);
    }

    private static CallbackDataDefect ValidateRecord(
        IMethodSymbol constructor,
        IPropertySymbol[] properties,
        out string? detail)
    {
        detail = null;

        var parameterNames = new HashSet<string>(
            constructor.Parameters.Select(static parameter => parameter.Name),
            StringComparer.Ordinal);

        var extra = properties.FirstOrDefault(property => !parameterNames.Contains(property.Name));

        if (extra is not null)
        {
            detail = $"declares member '{extra.Name}' outside the primary constructor";

            return CallbackDataDefect.UnsupportedMember;
        }

        var unsupported = constructor.Parameters.FirstOrDefault(parameter => !IsSupportedType(parameter.Type));

        if (unsupported is null)
        {
            return CallbackDataDefect.None;
        }

        detail = $"has an unsupported member '{unsupported.Name}' of type '{unsupported.Type.ToDisplayString()}'";

        return CallbackDataDefect.UnsupportedMember;
    }

    private static CallbackDataDefect ValidateClass(
        INamedTypeSymbol type,
        IPropertySymbol[] properties,
        out string? detail)
    {
        if (HasParameterlessConstructor(type))
        {
            return ValidateMembers(properties, out detail);
        }

        detail = null;

        return CallbackDataDefect.NoUsableConstructor;
    }

    private static CallbackDataDefect ValidateMembers(IPropertySymbol[] properties, out string? detail)
    {
        detail = null;

        if (properties.Length == 0)
        {
            detail = "declares no serializable members";

            return CallbackDataDefect.UnsupportedMember;
        }

        var readOnly = properties.FirstOrDefault(static property
            => property.SetMethod is null
               || property.SetMethod.DeclaredAccessibility != Accessibility.Public);

        if (readOnly is not null)
        {
            detail = $"declares read-only member '{readOnly.Name}'";

            return CallbackDataDefect.UnsupportedMember;
        }

        var unsupported = properties.FirstOrDefault(static property => !IsSupportedType(property.Type));

        if (unsupported is null)
        {
            return CallbackDataDefect.None;
        }

        detail = $"has an unsupported member '{unsupported.Name}' of type '{unsupported.Type.ToDisplayString()}'";

        return CallbackDataDefect.UnsupportedMember;
    }

    private static IMethodSymbol? FindPrimaryConstructor(INamedTypeSymbol type)
    {
        if (!type.IsRecord)
        {
            return null;
        }

        return type.InstanceConstructors.FirstOrDefault(constructor
            => constructor.Parameters.Length > 0
               && constructor.Parameters.All(parameter => HasProperty(type, parameter.Name)));
    }

    private static bool HasProperty(INamedTypeSymbol type, string name)
    {
        return type.GetMembers(name).OfType<IPropertySymbol>().Any();
    }

    private static bool HasParameterlessConstructor(INamedTypeSymbol type)
    {
        return type.InstanceConstructors.Any(static constructor
            => constructor.Parameters.Length == 0
               && constructor.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal);
    }

    private static bool IsSupportedType(ITypeSymbol type)
    {
        if (type.TypeKind == TypeKind.Enum)
        {
            return true;
        }

        return type.SpecialType is SpecialType.System_String
            or SpecialType.System_Boolean
            or SpecialType.System_SByte
            or SpecialType.System_Byte
            or SpecialType.System_Int16
            or SpecialType.System_UInt16
            or SpecialType.System_Int32
            or SpecialType.System_UInt32
            or SpecialType.System_Int64
            or SpecialType.System_UInt64;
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
