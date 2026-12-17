using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Trivium.Generators.Handlers;

/// <summary>Builds the model the shape validator looks at, without retaining any Roslyn symbol.</summary>
internal static class HandlerModelFactory
{
    internal const string IgnoreCaseName = "IgnoreCase";
    internal const string LanguageName = "Language";
    internal const string CallbackDataAttribute = "Trivium.Routing.Attributes.CallbackDataAttribute";
    internal const string BotAttribute = "Trivium.Routing.Attributes.BotAttribute";
    internal const string CommandDescriptionAttribute = "Trivium.Routing.Attributes.CommandDescriptionAttribute";
    internal const string CommandOrderAttribute = "Trivium.Routing.Attributes.CommandOrderAttribute";
    internal const string CommandHiddenAttribute = "Trivium.Routing.Attributes.CommandHiddenAttribute";
    internal const string CommandScopeAttribute = "Trivium.Routing.Attributes.CommandScopeAttribute";
    internal const string CommandEphemeralAttribute = "Trivium.Routing.Attributes.CommandEphemeralAttribute";
    internal const string ContextType = "Trivium.TriviumContext";
    internal const string CommandArgumentsType = "Trivium.Routing.CommandArguments";
    internal const string GuardInterface = "Trivium.Dispatch.IUpdateGuard";

    internal static HandlerDeclaration? Create(GeneratorSyntaxContext context, CancellationToken ct)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, ct) is not IMethodSymbol method)
        {
            return null;
        }

        var routes = CreateRoutes(method, ct);
        if (routes.Count == 0)
        {
            return null;
        }

        var parameters = CreateParameters(method, routes);
        var containingType = method.ContainingType;
        var typeName = containingType.ToDisplayString();
        var bots = CreateBots(method, ct);
        var guards = CreateGuards(method);
        var commandMetadata = CreateCommandMetadata(method, ct);

        return new HandlerDeclaration(
            $"{typeName}.{method.Name}",
            method.Name,
            typeName,
            method.IsStatic,
            method.ReturnType.ToDisplayString(),
            IsSupportedReturnType(method.ReturnType),
            IsAccessible(method),
            method.IsGenericMethod,
            bots,
            guards,
            routes,
            commandMetadata,
            parameters,
            method.Locations[0]);
    }

    /// <summary>Gets a value indicating whether generated code in the same assembly can name the type.</summary>
    internal static bool IsAccessible(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (!IsAccessible(current.DeclaredAccessibility) || current.IsFileLocal)
            {
                return false;
            }
        }

        return true;
    }

    private static EquatableArray<BotDeclaration> CreateBots(IMethodSymbol method, CancellationToken ct)
    {
        var methodBots = ReadBots(method.GetAttributes(), method.Locations[0], ct);

        return methodBots.Count > 0
            ? methodBots
            : ReadBots(method.ContainingType.GetAttributes(), method.ContainingType.Locations[0], ct);
    }

    private static EquatableArray<BotDeclaration> ReadBots(
        ImmutableArray<AttributeData> attributes,
        Location fallbackLocation,
        CancellationToken ct)
    {
        var builder = ImmutableArray.CreateBuilder<BotDeclaration>();
        var names = new HashSet<string>(StringComparer.Ordinal);

        foreach (var attribute in attributes)
        {
            if (attribute.AttributeClass is not { } attributeClass
                || !string.Equals(attributeClass.ToDisplayString(), BotAttribute, StringComparison.Ordinal)
                || attribute.ConstructorArguments.Length == 0
                || attribute.ConstructorArguments[0].Value is not string name
                || !names.Add(name))
            {
                continue;
            }

            var location = attribute.ApplicationSyntaxReference is { } reference
                ? reference.GetSyntax(ct).GetLocation()
                : fallbackLocation;

            builder.Add(new BotDeclaration(name, location));
        }

        return new EquatableArray<BotDeclaration>(builder.ToImmutable());
    }

    private static EquatableArray<GuardDeclaration> CreateGuards(IMethodSymbol method)
    {
        var builder = ImmutableArray.CreateBuilder<GuardDeclaration>();

        AddGuards(builder, method.ContainingType.GetAttributes());
        AddGuards(builder, method.GetAttributes());

        return new EquatableArray<GuardDeclaration>(builder.ToImmutable());
    }

    private static CommandMetadataDeclaration CreateCommandMetadata(IMethodSymbol method, CancellationToken ct)
    {
        var descriptions = ImmutableArray.CreateBuilder<CommandDescriptionDeclaration>();
        int? order = null;
        var hidden = false;
        CommandScopeDeclaration? scope = null;
        var ephemeral = false;
        Location? firstLocation = null;

        foreach (var attribute in method.GetAttributes())
        {
            if (attribute.AttributeClass is not { } attributeClass)
            {
                continue;
            }

            var attributeName = attributeClass.ToDisplayString();
            var location = GetAttributeLocation(attribute, method, ct);

            switch (attributeName)
            {
                case CommandDescriptionAttribute:
                {
                    var description = attribute.ConstructorArguments.Length > 0
                        ? attribute.ConstructorArguments[0].Value as string ?? string.Empty
                        : string.Empty;

                    var languageArgument = attribute.NamedArguments.FirstOrDefault(static argument =>
                        string.Equals(argument.Key, LanguageName, StringComparison.Ordinal));

                    var language = languageArgument.Value.Value as string;

                    descriptions.Add(new CommandDescriptionDeclaration(description, language, location));
                    firstLocation ??= location;
                    break;
                }

                case CommandOrderAttribute:
                {
                    order = attribute.ConstructorArguments.Length > 0
                            && attribute.ConstructorArguments[0].Value is int value
                        ? value
                        : 0;

                    firstLocation ??= location;
                    break;
                }

                case CommandHiddenAttribute:
                {
                    hidden = true;
                    firstLocation ??= location;
                    break;
                }

                case CommandScopeAttribute:
                {
                    var name = attribute.ConstructorArguments.Length > 0
                        ? GetEnumMemberName(attribute.ConstructorArguments[0])
                        : null;

                    scope = new CommandScopeDeclaration(name, location);
                    firstLocation ??= location;
                    break;
                }

                case CommandEphemeralAttribute:
                {
                    ephemeral = true;
                    firstLocation ??= location;
                    break;
                }
            }
        }

        return new CommandMetadataDeclaration(
            new EquatableArray<CommandDescriptionDeclaration>(descriptions.ToImmutable()),
            order,
            hidden,
            scope,
            ephemeral,
            firstLocation);
    }

    private static Location GetAttributeLocation(AttributeData attribute, IMethodSymbol method, CancellationToken ct)
    {
        return attribute.ApplicationSyntaxReference is { } reference
            ? reference.GetSyntax(ct).GetLocation()
            : method.Locations[0];
    }

    private static string? GetEnumMemberName(TypedConstant constant)
    {
        if (constant.Type is not INamedTypeSymbol enumType)
        {
            return null;
        }

        var field = enumType.GetMembers()
            .OfType<IFieldSymbol>()
            .FirstOrDefault(candidate => candidate.HasConstantValue && Equals(candidate.ConstantValue, constant.Value));

        return field?.Name;
    }

    private static void AddGuards(
        ImmutableArray<GuardDeclaration>.Builder builder,
        ImmutableArray<AttributeData> attributes)
    {
        foreach (var attribute in attributes)
        {
            if (attribute.AttributeClass is { } attributeClass && IsGuardAttribute(attributeClass))
            {
                builder.Add(new GuardDeclaration(CreateGuardExpression(attribute, attributeClass)));
            }
        }
    }

    private static bool IsGuardAttribute(INamedTypeSymbol attributeClass)
    {
        return attributeClass.AllInterfaces.Any(implemented =>
            string.Equals(implemented.ToDisplayString(), GuardInterface, StringComparison.Ordinal));
    }

    private static string CreateGuardExpression(AttributeData attribute, INamedTypeSymbol attributeClass)
    {
        var typeName = attributeClass.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var arguments = attribute.ConstructorArguments.Select(RenderConstant);
        var expression = $"new {typeName}({string.Join(", ", arguments)})";

        if (attribute.NamedArguments.IsDefaultOrEmpty)
        {
            return expression;
        }

        var namedArguments = attribute.NamedArguments
            .Select(argument => $"{argument.Key} = {RenderConstant(argument.Value)}");

        return $"{expression} {{ {string.Join(", ", namedArguments)} }}";
    }

    private static string RenderConstant(TypedConstant constant)
    {
        return constant.Kind switch
        {
            TypedConstantKind.Primitive => RenderPrimitive(constant.Value),
            TypedConstantKind.Enum => RenderEnumConstant(constant),
            TypedConstantKind.Type => RenderTypeConstant(constant),
            TypedConstantKind.Array => RenderArrayConstant(constant),
            _ => "null"
        };
    }

    private static string RenderEnumConstant(TypedConstant constant)
    {
        var typeName = constant.Type?.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        return $"({typeName})({RenderPrimitive(constant.Value)})";
    }

    private static string RenderTypeConstant(TypedConstant constant)
    {
        return constant.Value is ITypeSymbol type
            ? $"typeof({type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)})"
            : "null";
    }

    private static string RenderArrayConstant(TypedConstant constant)
    {
        if (constant.Values.IsDefaultOrEmpty)
        {
            return "null";
        }

        var items = constant.Values.Select(RenderConstant);

        return $"new[] {{ {string.Join(", ", items)} }}";
    }

    private static string RenderPrimitive(object? value)
    {
        return value switch
        {
            null => "null",
            string text => SymbolDisplay.FormatLiteral(text, quote: true),
            char character => SymbolDisplay.FormatLiteral(character, quote: true),
            bool boolean => boolean ? "true" : "false",
            int integer => integer.ToString(CultureInfo.InvariantCulture),
            uint unsignedInteger => unsignedInteger.ToString(CultureInfo.InvariantCulture) + "U",
            long longInteger => longInteger.ToString(CultureInfo.InvariantCulture) + "L",
            ulong unsignedLong => unsignedLong.ToString(CultureInfo.InvariantCulture) + "UL",
            short shortInteger => $"(short){shortInteger.ToString(CultureInfo.InvariantCulture)}",
            ushort unsignedShort => $"(ushort){unsignedShort.ToString(CultureInfo.InvariantCulture)}",
            byte byteValue => $"(byte){byteValue.ToString(CultureInfo.InvariantCulture)}",
            sbyte signedByte => $"(sbyte){signedByte.ToString(CultureInfo.InvariantCulture)}",
            float number => number.ToString("R", CultureInfo.InvariantCulture) + "F",
            double number => number.ToString("R", CultureInfo.InvariantCulture) + "D",
            decimal number => number.ToString(CultureInfo.InvariantCulture) + "M",
            _ => throw new InvalidOperationException($"Unsupported guard attribute argument value '{value}'.")
        };
    }

    private static EquatableArray<RouteDeclaration> CreateRoutes(IMethodSymbol method, CancellationToken ct)
    {
        var builder = ImmutableArray.CreateBuilder<RouteDeclaration>();

        foreach (var attribute in method.GetAttributes())
        {
            var attributeClass = attribute.AttributeClass;
            if (attributeClass is null)
            {
                continue;
            }

            var metadataName = attributeClass.ToDisplayString();
            UpdateKind? kind;

            if (string.Equals(metadataName, UpdateKindExtensions.UpdateHandlerAttribute, StringComparison.Ordinal))
            {
                kind = ReadKind(attribute);
            }
            else if (TryGetKind(metadataName, out var fixedKind))
            {
                kind = fixedKind;
            }
            else
            {
                continue;
            }

            var location = attribute.ApplicationSyntaxReference is { } reference
                ? reference.GetSyntax(ct).GetLocation()
                : method.Locations[0];

            var template = ReadTemplateMetadata(attribute);

            builder.Add(new RouteDeclaration(kind, template, location));
        }

        return new EquatableArray<RouteDeclaration>(builder.ToImmutable());
    }

    private static TemplateMetadata? ReadTemplateMetadata(AttributeData attribute)
    {
        string? text = null;

        foreach (var argument in attribute.ConstructorArguments)
        {
            if (argument.Value is not string value)
            {
                continue;
            }

            text = value;

            break;
        }

        if (text is null)
        {
            return null;
        }

        var ignoreCaseArgument = attribute.NamedArguments
            .FirstOrDefault(static argument => string.Equals(argument.Key, IgnoreCaseName, StringComparison.Ordinal));
        var ignoreCase = ignoreCaseArgument.Value.Value is true;

        return new TemplateMetadata(text, ignoreCase);
    }

    private static bool TryGetKind(string attributeName, out UpdateKind kind)
    {
        kind = Enum.GetValues(typeof(UpdateKind))
            .Cast<UpdateKind>()
            .FirstOrDefault(candidate =>
                string.Equals(candidate.GetAttributeName(), attributeName, StringComparison.Ordinal));

        return kind != UpdateKind.Unknown;
    }

    private static bool IsPayloadType(string typeName)
    {
        return Enum.GetValues(typeof(UpdateKind))
            .Cast<UpdateKind>()
            .Any(kind => string.Equals(kind.GetPayloadTypeName(), typeName, StringComparison.Ordinal));
    }

    private static UpdateKind? ReadKind(AttributeData attribute)
    {
        if (attribute.ConstructorArguments.Length == 0)
        {
            return null;
        }

        if (attribute.ConstructorArguments[0].Value is int value
            and >= (int)UpdateKind.Unknown
            and <= (int)UpdateKind.StoppedMessageGeneration)
        {
            return (UpdateKind)value;
        }

        return UpdateKind.Unknown;
    }

    private static EquatableArray<ParameterDeclaration> CreateParameters(
        IMethodSymbol method,
        EquatableArray<RouteDeclaration> routes)
    {
        string? commonPayload = null;
        var hasCommonPayload = routes.Count > 0;

        foreach (var route in routes.Items)
        {
            var payload = route.Kind is { } kind ? kind.GetPayloadTypeName() : null;

            if (payload is null)
            {
                hasCommonPayload = false;

                break;
            }

            if (commonPayload is null)
            {
                commonPayload = payload;
            }
            else if (!string.Equals(commonPayload, payload, StringComparison.Ordinal))
            {
                hasCommonPayload = false;

                break;
            }
        }

        var builder = ImmutableArray.CreateBuilder<ParameterDeclaration>();

        foreach (var parameter in method.Parameters)
        {
            var typeName = parameter.Type.ToDisplayString();
            var slot = GetSlot(parameter);

            builder.Add(new ParameterDeclaration(
                parameter.Name,
                typeName,
                slot,
                parameter.RefKind is RefKind.None && !parameter.IsParams,
                slot is ParameterSlot.Payload
                && hasCommonPayload
                && string.Equals(commonPayload, typeName, StringComparison.Ordinal),
                parameter.Locations[0]));
        }

        return new EquatableArray<ParameterDeclaration>(builder.ToImmutable());
    }

    private static ParameterSlot GetSlot(IParameterSymbol parameter)
    {
        var typeName = parameter.Type.ToDisplayString();

        if (string.Equals(typeName, ContextType, StringComparison.Ordinal))
        {
            return ParameterSlot.Context;
        }

        if (string.Equals(typeName, "System.Threading.CancellationToken", StringComparison.Ordinal))
        {
            return ParameterSlot.CancellationToken;
        }

        if (string.Equals(typeName, CommandArgumentsType, StringComparison.Ordinal))
        {
            return ParameterSlot.Arguments;
        }

        if (IsCallbackData(parameter.Type))
        {
            return ParameterSlot.CallbackData;
        }

        return IsPayloadType(typeName) ? ParameterSlot.Payload : ParameterSlot.Unsupported;
    }

    private static bool IsCallbackData(ITypeSymbol type)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (attribute.AttributeClass is { } attributeClass
                && string.Equals(
                    attributeClass.ToDisplayString(),
                    CallbackDataAttribute,
                    StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSupportedReturnType(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named)
        {
            return false;
        }

        var definition = named.OriginalDefinition.ToDisplayString();

        return definition is "System.Threading.Tasks.Task"
            or "System.Threading.Tasks.ValueTask"
            or "System.Threading.Tasks.Task<TResult>"
            or "System.Threading.Tasks.ValueTask<TResult>";
    }

    private static bool IsAccessible(IMethodSymbol method)
    {
        if (method.MethodKind is MethodKind.LocalFunction or MethodKind.ExplicitInterfaceImplementation)
        {
            return false;
        }

        return IsAccessible(method.DeclaredAccessibility) && IsAccessible(method.ContainingType);
    }

    private static bool IsAccessible(Accessibility accessibility)
    {
        return accessibility is Accessibility.Public
            or Accessibility.Internal
            or Accessibility.ProtectedOrInternal;
    }
}
