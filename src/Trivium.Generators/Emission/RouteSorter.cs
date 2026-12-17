using System.Collections.Immutable;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>
/// The order in which routes become table entries: handler name, template text, kind, then source position. The table
/// assigns identifiers by this order, so the generated invoker must switch on the same sequence.
/// </summary>
internal static class RouteSorter
{
    internal static ImmutableArray<RouteEntry> Sort(ImmutableArray<HandlerDeclaration> handlers)
    {
        return
        [
            .. handlers
                .SelectMany(static handler => handler.Routes.Items.Select(route => new RouteEntry(handler, route)))
                .OrderBy(static entry => entry.Handler.Name, StringComparer.Ordinal)
                .ThenBy(static entry => entry.Route.Template?.Text ?? string.Empty, StringComparer.Ordinal)
                .ThenBy(static entry => entry.Route.Kind.HasValue ? (int)entry.Route.Kind.Value : -1)
                .ThenBy(static entry => entry.Route.Location.SourceSpan.Start)
        ];
    }
}
