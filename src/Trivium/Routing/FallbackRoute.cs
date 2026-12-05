using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>The table's single catch-all route: it matches any update no other route answered.</summary>
public sealed class FallbackRoute : Route
{
    /// <summary>Initializes the fallback route.</summary>
    public FallbackRoute()
    {
    }

    internal override UpdateKind? RouteKind => null;

    internal override RoutePattern? Pattern => null;
}
