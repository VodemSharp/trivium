using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>A handler method reduced to the facts the shape validator needs.</summary>
internal sealed class HandlerDeclaration : IEquatable<HandlerDeclaration>
{
    internal HandlerDeclaration(
        string name,
        string methodName,
        string containingType,
        bool isStatic,
        string returnTypeName,
        bool returnsSupportedType,
        bool isAccessible,
        bool isGeneric,
        EquatableArray<RouteDeclaration> routes,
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
        Routes = routes;
        Parameters = parameters;
        Location = location;
    }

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

    /// <summary>Gets the route attributes on the method.</summary>
    internal EquatableArray<RouteDeclaration> Routes { get; }

    /// <summary>Gets the method parameters.</summary>
    internal EquatableArray<ParameterDeclaration> Parameters { get; }

    /// <summary>Gets the method location, used for diagnostics.</summary>
    internal Location Location { get; }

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
            && Routes.Equals(other.Routes)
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
        hash = (hash * 397) ^ Routes.GetHashCode();
        hash = (hash * 397) ^ Parameters.GetHashCode();
        hash = (hash * 397) ^ Location.GetHashCode();

        return hash;
    }
}
