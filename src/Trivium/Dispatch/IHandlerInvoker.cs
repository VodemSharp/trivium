using Trivium.Identifiers;

namespace Trivium.Dispatch;

/// <summary>Calls the handler bound to a route without reflection.</summary>
public interface IHandlerInvoker
{
    /// <summary>Gets a value indicating whether a handler is bound to the route.</summary>
    /// <param name="routeId">The route identifier.</param>
    /// <returns><see langword="true"/> when the route has a handler.</returns>
    bool CanInvoke(RouteId routeId);

    /// <summary>Invokes the route's handler.</summary>
    /// <param name="routeId">The matched route identifier.</param>
    /// <param name="ctx">The update context.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>A task that completes when the handler finishes.</returns>
    ValueTask InvokeAsync(RouteId routeId, TriviumContext ctx, CancellationToken ct);
}
