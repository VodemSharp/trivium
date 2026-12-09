using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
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
    private readonly Dictionary<UpdateKind, TemplateRoute[]> _templatesByKind;
    private readonly Dictionary<int, TemplateRoute[]> _callbacksBySegmentCount;
    private readonly Dictionary<UpdateKind, Dictionary<string, TemplateRoute>> _exactOrdinal;
    private readonly Dictionary<UpdateKind, Dictionary<string, TemplateRoute>> _exactIgnoreCase;

    private TriviumRouteTable(Route[] routes)
    {
        Routes = new ReadOnlyCollection<Route>(routes);

        // One fallback and one default per kind; the generator mirrors these slots as TRIVIUM0003.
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

        var templates = routes.OfType<TemplateRoute>().ToArray();

        _templatesByKind = templates
            .GroupBy(static route => route.RouteKind!.Value)
            .ToDictionary(
                static group => group.Key,
                static group => RankByPrecedence(group));

        _callbacksBySegmentCount = templates
            .Where(static route => route.Pattern.IsColonSeparated)
            .GroupBy(static route => route.Pattern.Segments.Length)
            .ToDictionary(
                static group => group.Key,
                static group => RankByPrecedence(group));

        var exactOrdinal = new Dictionary<UpdateKind, Dictionary<string, TemplateRoute>>();
        var exactIgnoreCase = new Dictionary<UpdateKind, Dictionary<string, TemplateRoute>>();

        foreach (var route in templates)
        {
            if (route.Pattern.Parameters.Length != 0)
            {
                continue;
            }

            var kind = route.RouteKind!.Value;
            var target = route.Pattern.IgnoreCase ? exactIgnoreCase : exactOrdinal;

            if (!target.TryGetValue(kind, out var routesByText))
            {
                routesByText = new Dictionary<string, TemplateRoute>(
                    route.Pattern.IgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

                target[kind] = routesByText;
            }

            routesByText[CreateCanonicalText(route.Pattern)] = route;
        }

        _exactOrdinal = exactOrdinal;
        _exactIgnoreCase = exactIgnoreCase;
    }

    /// <summary>Gets the routes in declaration order, with their assigned identifiers.</summary>
    public IReadOnlyList<Route> Routes { get; }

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

    internal bool TryFindDefault(UpdateKind kind, [MaybeNullWhen(false)] out DefaultRoute route)
    {
        return _defaults.TryGetValue(kind, out route);
    }

    internal IReadOnlyList<TemplateRoute> FindTemplates(UpdateKind kind)
    {
        return _templatesByKind.TryGetValue(kind, out var routes) ? routes : [];
    }

    internal IReadOnlyList<TemplateRoute> FindCallbackTemplates(int segmentCount)
    {
        return _callbacksBySegmentCount.TryGetValue(segmentCount, out var routes) ? routes : [];
    }

    internal bool TryFindExact(UpdateKind kind, string source, [MaybeNullWhen(false)] out TemplateRoute route)
    {
        if (_exactOrdinal.TryGetValue(kind, out var ordinal) && ordinal.TryGetValue(source, out route))
        {
            return true;
        }

        if (_exactIgnoreCase.TryGetValue(kind, out var insensitive) && insensitive.TryGetValue(source, out route))
        {
            return true;
        }

        route = null;

        return false;
    }

    private static void RejectOverlaps(Route[] routes)
    {
        for (var left = 0; left < routes.Length; left++)
        {
            for (var right = left + 1; right < routes.Length; right++)
            {
                if (routes[left] is not TemplateRoute leftRoute
                    || routes[right] is not TemplateRoute rightRoute
                    || !Overlaps(leftRoute, rightRoute))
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

    private static TemplateRoute[] RankByPrecedence(IEnumerable<TemplateRoute> routes)
    {
        return [.. routes
            .OrderByDescending(static route => route.Pattern.LiteralSegments)
            .ThenByDescending(static route => route.Pattern.LiteralCharacters)
            .ThenByDescending(static route => route.Pattern.Segments.Length)
            .ThenBy(static route => route.Id.Value)];
    }

    private static string CreateCanonicalText(RoutePattern pattern)
    {
        return string.Join(
            pattern.IsColonSeparated ? ":" : " ",
            pattern.Segments.Select(static segment => segment.Literal));
    }

    // Mirrored by Trivium.Generators/Routing/RouteTemplate.Overlaps; update both and RouteTemplateTests together.
    private static bool Overlaps(TemplateRoute left, TemplateRoute right)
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
