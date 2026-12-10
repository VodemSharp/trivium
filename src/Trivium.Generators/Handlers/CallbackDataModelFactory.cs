using System.Collections.Immutable;
using System.Globalization;
using System.Text;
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

    private const string JsonPropertyNameAttribute = "System.Text.Json.Serialization.JsonPropertyNameAttribute";
    private const string VersionKey = "v";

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
        var defect = GetDefect(type, ct, version, out var detail, out var shape);

        return new CallbackDataDeclaration(type.ToDisplayString(), defect, detail, version, shape, location);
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
        out string? detail,
        out CallbackDataShape shape)
    {
        detail = null;
        shape = new CallbackDataShape(default, usesPrimaryConstructor: false);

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
            .Where(static property => property is
            {
                IsStatic: false,
                Parameters.Length: 0,
                DeclaredAccessibility: Accessibility.Public
            })
            .ToArray();

        var constructor = FindPrimaryConstructor(type);

        if (constructor is null)
        {
            var defect = ValidateClass(type, properties, out detail);

            if (defect is not CallbackDataDefect.None)
            {
                return defect;
            }

            var created = CreateClassMembers(properties, out detail);

            if (created is null)
            {
                return CallbackDataDefect.UnsupportedMember;
            }

            shape = new CallbackDataShape(created.Value, usesPrimaryConstructor: false);

            return CallbackDataDefect.None;
        }

        var recordDefect = ValidateRecord(constructor, properties, out detail);

        if (recordDefect is not CallbackDataDefect.None)
        {
            return recordDefect;
        }

        var recordMembers = CreateRecordMembers(constructor, properties, out detail);

        if (recordMembers is null)
        {
            return CallbackDataDefect.UnsupportedMember;
        }

        shape = new CallbackDataShape(recordMembers.Value, usesPrimaryConstructor: true);

        return CallbackDataDefect.None;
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
               || property.SetMethod.DeclaredAccessibility !=
               Accessibility.Public);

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

    private static EquatableArray<CallbackDataMemberDeclaration>? CreateClassMembers(
        IPropertySymbol[] properties,
        out string? detail)
    {
        var used = new HashSet<string>(StringComparer.Ordinal)
        {
            VersionKey
        };

        var builder = ImmutableArray.CreateBuilder<CallbackDataMemberDeclaration>(properties.Length);

        foreach (var property in properties)
        {
            var key = CreateKey(property, used, out detail);

            if (key is null
                || !TryGetMemberKind(property.Type, out var kind, out var underlyingKind))
            {
                return null;
            }

            builder.Add(
                new CallbackDataMemberDeclaration(
                    property.Name,
                    GetTypeName(property.Type),
                    key,
                    kind,
                    underlyingKind,
                    IsNullable(property.Type)));
        }

        detail = null;

        return new EquatableArray<CallbackDataMemberDeclaration>(builder.ToImmutable());
    }

    private static EquatableArray<CallbackDataMemberDeclaration>? CreateRecordMembers(
        IMethodSymbol constructor,
        IPropertySymbol[] properties,
        out string? detail)
    {
        var used = new HashSet<string>(StringComparer.Ordinal)
        {
            VersionKey
        };

        var builder = ImmutableArray.CreateBuilder<CallbackDataMemberDeclaration>(constructor.Parameters.Length);

        foreach (var parameter in constructor.Parameters)
        {
            var property = properties.FirstOrDefault(candidate =>
                string.Equals(candidate.Name, parameter.Name, StringComparison.Ordinal));

            if (property is null)
            {
                detail = $"declares a parameter '{parameter.Name}' without a matching property";

                return null;
            }

            var key = CreateKey(property, used, out detail);

            if (key is null
                || !TryGetMemberKind(parameter.Type, out var kind, out var underlyingKind))
            {
                return null;
            }

            builder.Add(
                new CallbackDataMemberDeclaration(
                    parameter.Name,
                    GetTypeName(parameter.Type),
                    key,
                    kind,
                    underlyingKind,
                    IsNullable(parameter.Type)));
        }

        detail = null;

        return new EquatableArray<CallbackDataMemberDeclaration>(builder.ToImmutable());
    }

    private static string? CreateKey(IPropertySymbol property, HashSet<string> used, out string? detail)
    {
        detail = null;

        var authorKey = ReadJsonPropertyName(property);

        if (authorKey is null)
        {
            return CreateHashedKey(property.Name, used);
        }

        if (string.Equals(authorKey, VersionKey, StringComparison.Ordinal))
        {
            detail = $"uses the reserved key '{VersionKey}' on member '{property.Name}'";

            return null;
        }

        if (used.Add(authorKey))
        {
            return authorKey;
        }

        detail = $"declares the duplicate key '{authorKey}' on member '{property.Name}'";

        return null;
    }

    private static string? ReadJsonPropertyName(IPropertySymbol property)
    {
        return property.GetAttributes()
            .Select(ReadName)
            .FirstOrDefault(static name => name is not null);
    }

    private static string? ReadName(AttributeData attribute)
    {
        if (!string.Equals(
                attribute.AttributeClass?.ToDisplayString(),
                JsonPropertyNameAttribute,
                StringComparison.Ordinal))
        {
            return null;
        }

        return attribute.ConstructorArguments.Length == 1
            ? attribute.ConstructorArguments[0].Value as string
            : null;
    }

    private static string CreateHashedKey(string name, HashSet<string> used)
    {
        var hash = 2166136261u;

        foreach (var character in name)
        {
            hash ^= character;
            hash *= 16777619u;
        }

        var digits = ToBase36(hash);
        var length = 3;

        while (true)
        {
            var candidate = digits.Length <= length ? digits : digits.Substring(0, length);

            if (used.Add(candidate))
            {
                return candidate;
            }

            if (length >= digits.Length)
            {
                return CreateFallbackKey(candidate, used);
            }

            length++;
        }
    }

    private static string CreateFallbackKey(string candidate, HashSet<string> used)
    {
        for (var suffix = 1; ; suffix++)
        {
            var fallback = candidate + "_" + suffix.ToString(CultureInfo.InvariantCulture);

            if (used.Add(fallback))
            {
                return fallback;
            }
        }
    }

    private static bool IsNullable(ITypeSymbol type)
    {
        return type is
        {
            IsReferenceType: true,
            NullableAnnotation: NullableAnnotation.Annotated
        };
    }

    private static string GetTypeName(ITypeSymbol type)
    {
        return type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
    }

    private static string ToBase36(uint value)
    {
        const string digits = "0123456789abcdefghijklmnopqrstuvwxyz";

        if (value == 0)
        {
            return "0";
        }

        var builder = new StringBuilder();

        while (value > 0)
        {
            builder.Insert(0, digits[(int)(value % 36)]);
            value /= 36u;
        }

        return builder.ToString();
    }

    private static bool TryGetMemberKind(
        ITypeSymbol type,
        out CallbackDataMemberKind kind,
        out CallbackDataMemberKind underlyingKind)
    {
        underlyingKind = CallbackDataMemberKind.Int32;

        if (type is INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType)
        {
            kind = CallbackDataMemberKind.Enum;

            return enumType.EnumUnderlyingType is { } underlying
                   && TryGetIntegerKind(underlying.SpecialType, out underlyingKind);
        }

        var specialKind = type.SpecialType switch
        {
            SpecialType.System_String => (CallbackDataMemberKind?)CallbackDataMemberKind.String,
            SpecialType.System_Boolean => CallbackDataMemberKind.Boolean,
            _ => null
        };

        if (specialKind is not { } mapped)
        {
            return TryGetIntegerKind(type.SpecialType, out kind);
        }

        kind = mapped;

        return true;
    }

    private static bool TryGetIntegerKind(SpecialType specialType, out CallbackDataMemberKind kind)
    {
        var mapped = specialType switch
        {
            SpecialType.System_SByte => (CallbackDataMemberKind?)CallbackDataMemberKind.SByte,
            SpecialType.System_Byte => CallbackDataMemberKind.Byte,
            SpecialType.System_Int16 => CallbackDataMemberKind.Int16,
            SpecialType.System_UInt16 => CallbackDataMemberKind.UInt16,
            SpecialType.System_Int32 => CallbackDataMemberKind.Int32,
            SpecialType.System_UInt32 => CallbackDataMemberKind.UInt32,
            SpecialType.System_Int64 => CallbackDataMemberKind.Int64,
            SpecialType.System_UInt64 => CallbackDataMemberKind.UInt64,
            _ => null
        };

        kind = mapped ?? CallbackDataMemberKind.Int32;

        return mapped is not null;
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
        return type.TypeKind == TypeKind.Enum
               || type.SpecialType is SpecialType.System_String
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
