using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// A route descriptor: the data the matcher compares against, and nothing else. A table holds one of three shapes — a
/// <see cref="TemplateRoute"/> that matches text, a <see cref="DefaultRoute"/> that matches its kind alone, or a
/// <see cref="FallbackRoute"/> that catches every kind. Handlers are bound separately in an invoker keyed by
/// <see cref="Id"/>, so the table stays inspectable data rather than a second authoring model.
/// </summary>
public abstract class Route
{
    private protected Route()
    {
    }

    /// <summary>Gets the identifier assigned when the route joined its table.</summary>
    public RouteId Id { get; internal set; }

    /// <summary>Gets the optional name diagnostics and generated catalogs use for the route.</summary>
    public string? Name { get; init; }

    /// <summary>Gets the optional description generated command catalogs show.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// Gets the order the route is listed in generated catalogs. It does not affect matching or the route identifier.
    /// </summary>
    public int Order { get; init; }

    /// <summary>Gets a value indicating whether generated command catalogs leave the route out.</summary>
    public bool Hidden { get; init; }

    /// <summary>Gets the optional tags generated catalogs and diagnostics can group routes by.</summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    internal abstract UpdateKind? RouteKind { get; }

    internal abstract RoutePattern? Pattern { get; }

    internal static void EnsureKindIsKnown(UpdateKind kind)
    {
        if (kind == UpdateKind.Unknown)
        {
            throw new TriviumRoutingException(
                "A route cannot target UpdateKind.Unknown; the fallback route matches every update.");
        }
    }
}
