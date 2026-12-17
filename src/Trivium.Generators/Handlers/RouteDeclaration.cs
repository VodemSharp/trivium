using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Handlers;

/// <summary>
/// One route attribute on a handler method: the update kind it targets and its template metadata, or no template for a
/// default or fallback route.
/// </summary>
internal sealed class RouteDeclaration : IEquatable<RouteDeclaration>
{
    internal UpdateKind? Kind { get; }
    internal TemplateMetadata? Template { get; }
    internal Location Location { get; }

    internal RouteDeclaration(UpdateKind? kind, TemplateMetadata? template, Location location)
    {
        Kind = kind;
        Template = template;
        Location = location;
    }

    public bool Equals(RouteDeclaration? other)
    {
        return other is not null
            && Kind == other.Kind
            && Equals(Template, other.Template)
            && Location.Equals(other.Location);
    }

    public override bool Equals(object? obj)
    {
        return obj is RouteDeclaration other && Equals(other);
    }

    public override int GetHashCode()
    {
        var kind = Kind.HasValue ? (int)Kind.Value : 0;
        var hash = (kind * 397) ^ (Template?.GetHashCode() ?? 0);

        return unchecked((hash * 397) ^ Location.GetHashCode());
    }
}
