using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>One route attribute on a handler method: the update kind it targets and where it was written.</summary>
internal sealed class RouteDeclaration : IEquatable<RouteDeclaration>
{
    internal RouteDeclaration(UpdateKind? kind, Location location)
    {
        Kind = kind;
        Location = location;
    }

    internal UpdateKind? Kind { get; }

    internal Location Location { get; }

    public bool Equals(RouteDeclaration? other)
    {
        return other is not null
            && Kind == other.Kind
            && Location.Equals(other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is RouteDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var kind = Kind.HasValue ? (int)Kind.Value : 0;

        return unchecked((kind * 397) ^ Location.GetHashCode());
    }
}
