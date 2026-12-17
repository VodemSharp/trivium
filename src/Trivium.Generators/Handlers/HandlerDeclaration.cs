using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>A handler method reduced to the facts the shape validator needs.</summary>
internal sealed class HandlerDeclaration : IEquatable<HandlerDeclaration>
{
    /// <summary>Gets the containing type and method name, as written in diagnostics.</summary>
    internal string Name { get; }

    /// <summary>Gets the method name, used to emit the call site.</summary>
    internal string MethodName { get; }

    /// <summary>Gets the containing type, as written in diagnostics.</summary>
    internal string ContainingType { get; }

    /// <summary>Gets a value indicating whether the method is static.</summary>
    internal bool IsStatic { get; }

    /// <summary>Gets the return type, as written in diagnostics.</summary>
    internal string ReturnTypeName { get; }

    /// <summary>Gets a value indicating whether the return type is one of the supported task types.</summary>
    internal bool ReturnsSupportedType { get; }

    /// <summary>Gets a value indicating whether generated code in the same assembly can call the method.</summary>
    internal bool IsAccessible { get; }

    /// <summary>Gets a value indicating whether the method declares type parameters.</summary>
    internal bool IsGeneric { get; }

    /// <summary>Gets the bots this handler serves; empty when it serves every bot.</summary>
    internal EquatableArray<BotDeclaration> Bots { get; }

    /// <summary>Gets the guard attributes attached to the handler or its controller, in evaluation order.</summary>
    internal EquatableArray<GuardDeclaration> Guards { get; }

    /// <summary>Gets the route attributes on the method.</summary>
    internal EquatableArray<RouteDeclaration> Routes { get; }

    /// <summary>Gets the command metadata declared on the method.</summary>
    internal CommandMetadataDeclaration CommandMetadata { get; }

    /// <summary>Gets the method parameters.</summary>
    internal EquatableArray<ParameterDeclaration> Parameters { get; }

    /// <summary>Gets the method location, used for diagnostics.</summary>
    internal Location Location { get; }

    internal HandlerDeclaration(
        string name,
        string methodName,
        string containingType,
        bool isStatic,
        string returnTypeName,
        bool returnsSupportedType,
        bool isAccessible,
        bool isGeneric,
        EquatableArray<BotDeclaration> bots,
        EquatableArray<GuardDeclaration> guards,
        EquatableArray<RouteDeclaration> routes,
        CommandMetadataDeclaration commandMetadata,
        EquatableArray<ParameterDeclaration> parameters,
        Location location)
    {
        Name = name;
        MethodName = methodName;
        ContainingType = containingType;
        IsStatic = isStatic;
        ReturnTypeName = returnTypeName;
        ReturnsSupportedType = returnsSupportedType;
        IsAccessible = isAccessible;
        IsGeneric = isGeneric;
        Bots = bots;
        Guards = guards;
        Routes = routes;
        CommandMetadata = commandMetadata;
        Parameters = parameters;
        Location = location;
    }

    /// <summary>Gets a value indicating whether this handler's routes serve the given bot.</summary>
    /// <param name="botName">The bot name, or <see langword="null"/> when the caller has none.</param>
    internal bool Serves(string? botName)
    {
        if (Bots.Count == 0)
        {
            return true;
        }

        return botName is not null
            && Bots.Items.Any(bot => string.Equals(bot.Name, botName, StringComparison.Ordinal));
    }

    public bool Equals(HandlerDeclaration? other)
    {
        return other is not null
            && string.Equals(Name, other.Name, StringComparison.Ordinal)
            && string.Equals(MethodName, other.MethodName, StringComparison.Ordinal)
            && string.Equals(ContainingType, other.ContainingType, StringComparison.Ordinal)
            && IsStatic == other.IsStatic
            && string.Equals(ReturnTypeName, other.ReturnTypeName, StringComparison.Ordinal)
            && ReturnsSupportedType == other.ReturnsSupportedType
            && IsAccessible == other.IsAccessible
            && IsGeneric == other.IsGeneric
            && Bots.Equals(other.Bots)
            && Guards.Equals(other.Guards)
            && Routes.Equals(other.Routes)
            && CommandMetadata.Equals(other.CommandMetadata)
            && Parameters.Equals(other.Parameters)
            && Location.Equals(other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is HandlerDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var hash = StringComparer.Ordinal.GetHashCode(Name);

        hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(MethodName);
        hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(ContainingType);
        hash = (hash * 397) ^ (IsStatic ? 1 : 0);
        hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(ReturnTypeName);
        hash = (hash * 397) ^ (ReturnsSupportedType ? 1 : 0);
        hash = (hash * 397) ^ (IsAccessible ? 1 : 0);
        hash = (hash * 397) ^ (IsGeneric ? 1 : 0);
        hash = (hash * 397) ^ Bots.GetHashCode();
        hash = (hash * 397) ^ Guards.GetHashCode();
        hash = (hash * 397) ^ Routes.GetHashCode();
        hash = (hash * 397) ^ CommandMetadata.GetHashCode();
        hash = (hash * 397) ^ Parameters.GetHashCode();
        hash = (hash * 397) ^ Location.GetHashCode();

        return hash;
    }
}
