using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>One route attribute on a handler method: the update kind it targets and the metadata it carries.</summary>
internal sealed class RouteDeclaration : IEquatable<RouteDeclaration>
{
    internal RouteDeclaration(UpdateKind? kind, RouteMetadata metadata, Location location)
    {
        Kind = kind;
        Metadata = metadata;
        Location = location;
    }

    internal UpdateKind? Kind { get; }

    internal RouteMetadata Metadata { get; }

    internal Location Location { get; }

    public bool Equals(RouteDeclaration? other)
    {
        return other is not null
            && Kind == other.Kind
            && Metadata.Equals(other.Metadata)
            && Location.Equals(other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is RouteDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var kind = Kind.HasValue ? (int)Kind.Value : 0;
        var hash = (kind * 397) ^ Metadata.GetHashCode();

        return unchecked((hash * 397) ^ Location.GetHashCode());
    }
}
