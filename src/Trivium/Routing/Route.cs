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
