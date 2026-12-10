using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>One declared route paired with the handler that owns it, in emitted route order.</summary>
internal sealed class RouteEntry
{
    internal RouteEntry(HandlerDeclaration handler, RouteDeclaration route)
    {
        Handler = handler;
        Route = route;
    }

    /// <summary>Gets the handler that declares the route.</summary>
    internal HandlerDeclaration Handler { get; }

    /// <summary>Gets the route metadata and location.</summary>
    internal RouteDeclaration Route { get; }
}
