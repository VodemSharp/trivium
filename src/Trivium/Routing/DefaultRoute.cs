using Trivium.Exceptions;
using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// A route that matches an update kind without looking at text. It runs only when no template matches the update.
/// </summary>
public sealed class DefaultRoute : Route
{
    /// <summary>Initializes a default route for one kind.</summary>
    /// <param name="kind">The update kind the route matches.</param>
    /// <exception cref="TriviumRoutingException">The kind is <see cref="UpdateKind.Unknown"/>.</exception>
    public DefaultRoute(UpdateKind kind)
    {
        EnsureKindIsKnown(kind);

        Kind = kind;
    }

    /// <summary>Gets the update kind the route matches.</summary>
    public UpdateKind Kind { get; }

    internal override UpdateKind? RouteKind => Kind;

    internal override RoutePattern? Pattern => null;
}
