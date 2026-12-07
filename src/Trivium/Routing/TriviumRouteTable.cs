using System.Collections.ObjectModel;
using System.Globalization;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// An immutable route table: the routes in declaration order, each with a sequential identifier, validated so that no
/// two routes can answer the same update.
/// </summary>
public sealed class TriviumRouteTable
{
    private readonly Dictionary<UpdateKind, DefaultRoute> _defaults;

    private TriviumRouteTable(Route[] routes)
    {
        Snapshot = routes;
        Routes = new ReadOnlyCollection<Route>(routes);

        var defaults = new Dictionary<UpdateKind, DefaultRoute>();
        FallbackRoute? fallback = null;

        foreach (var route in routes)
        {
            switch (route)
            {
                case FallbackRoute candidate:
                {
                    if (fallback is not null)
                    {
                        throw new TriviumRoutingException(
                            string.Create(
                                CultureInfo.InvariantCulture,
                                $"{Describe(fallback)} and {Describe(candidate)} both claim the fallback slot."));
                    }

                    fallback = candidate;

                    break;
                }

                case DefaultRoute defaultRoute:
                {
                    if (!defaults.TryAdd(defaultRoute.Kind, defaultRoute))
                    {
                        throw new TriviumRoutingException(
                            string.Create(
                                CultureInfo.InvariantCulture,
                                $"{Describe(defaults[defaultRoute.Kind])} and {Describe(defaultRoute)} " +
                                $"both claim the default slot for '{defaultRoute.Kind}'."));
                    }

                    break;
                }
            }
        }

        Fallback = fallback;
        _defaults = defaults;

        RejectOverlaps(routes);
    }

    /// <summary>Gets the routes in declaration order, with their assigned identifiers.</summary>
    public IReadOnlyList<Route> Routes { get; }

    internal Route[] Snapshot { get; }

    internal FallbackRoute? Fallback { get; }

    /// <summary>Builds the table, assigns identifiers in declaration order and rejects an ambiguous table.</summary>
    /// <param name="routes">The routes to include; identifiers are assigned in this order, starting at zero.</param>
    /// <returns>The immutable table.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="routes"/> is <see langword="null"/>.</exception>
    /// <exception cref="TriviumRoutingException">
    /// Thrown when two routes cannot be told apart, or when more than one route claims the same default or fallback
    /// slot. A route belongs to one table; adding it to another reassigns its identifier.
    /// </exception>
    public static TriviumRouteTable Create(IEnumerable<Route> routes)
    {
        ArgumentNullException.ThrowIfNull(routes);

        var ordered = routes
            .Select(static route => route
                ?? throw new TriviumRoutingException("A route table cannot contain a null route."))
            .ToArray();

        for (var index = 0; index < ordered.Length; index++)
        {
            ordered[index].Id = new RouteId(index);
        }

        return new TriviumRouteTable(ordered);
    }

    internal DefaultRoute? FindDefault(UpdateKind kind)
    {
        return _defaults.GetValueOrDefault(kind);
    }

    private static void RejectOverlaps(Route[] routes)
    {
        for (var left = 0; left < routes.Length; left++)
        {
            for (var right = left + 1; right < routes.Length; right++)
            {
                if (routes[left] is not TemplateRoute leftRoute
                    || routes[right] is not TemplateRoute rightRoute
                    || !Overlap(leftRoute, rightRoute))
                {
                    continue;
                }

                throw new TriviumRoutingException(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"{Describe(leftRoute)} ('{leftRoute.Text}') and {Describe(rightRoute)} " +
                        $"('{rightRoute.Text}') can both match a '{leftRoute.RouteKind}' update."));
            }
        }
    }

    private static string Describe(Route route)
    {
        return route.Name is { Length: > 0 } name ? $"Route '{name}'" : $"Route {route.Id.Value}";
    }

    private static bool Overlap(TemplateRoute left, TemplateRoute right)
    {
        if (left.RouteKind != right.RouteKind)
        {
            return false;
        }

        var leftSegments = left.Pattern.Segments;
        var rightSegments = right.Pattern.Segments;

        if (leftSegments.Length == 0 || leftSegments.Length != rightSegments.Length)
        {
            return false;
        }

        if (left.Pattern.LiteralSegments != right.Pattern.LiteralSegments)
        {
            return false;
        }

        var comparison = left.Pattern.IgnoreCase || right.Pattern.IgnoreCase
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        for (var index = 0; index < leftSegments.Length; index++)
        {
            var leftSegment = leftSegments[index];
            var rightSegment = rightSegments[index];

            if (leftSegment.IsParameter || rightSegment.IsParameter)
            {
                continue;
            }

            if (!string.Equals(leftSegment.Literal, rightSegment.Literal, comparison))
            {
                return false;
            }
        }

        return true;
    }
}
