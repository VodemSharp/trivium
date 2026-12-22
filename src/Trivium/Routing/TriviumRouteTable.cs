using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Trivium.Exceptions;
using Trivium.Identifiers;
using Trivium.Updates;

namespace Trivium.Routing;

/// <summary>
/// An immutable route table: the routes in declaration order, each with a sequential identifier, validated so that no
/// two routes can answer the same update for the same bot.
/// </summary>
public sealed class TriviumRouteTable
{
    private readonly Dictionary<UpdateKind, DefaultRoute[]> _defaultRoutes;
    private readonly FallbackRoute[] _fallbackRoutes;
    private readonly Dictionary<UpdateKind, TemplateRoute[]> _templateRoutesByKind;
    private readonly Dictionary<UpdateKind, Dictionary<int, TemplateRoute[]>> _colonRoutesByKindAndSegmentCount;
    private readonly Dictionary<UpdateKind, Dictionary<string, List<TemplateRoute>>> _exactOrdinalRoutes;
    private readonly Dictionary<UpdateKind, Dictionary<string, List<TemplateRoute>>> _exactIgnoreCaseRoutes;

    /// <summary>Gets the routes in declaration order, with their assigned identifiers.</summary>
    public IReadOnlyList<Route> Routes { get; }

    private TriviumRouteTable(Route[] routes)
    {
        Routes = new ReadOnlyCollection<Route>(routes);

        // One fallback and one default per kind for the same bot; the generator mirrors these slots as TRIVIUM0003.
        var defaultRoutes = new Dictionary<UpdateKind, List<DefaultRoute>>();
        var fallbackRoutes = new List<FallbackRoute>();

        foreach (var route in routes)
        {
            if (route.Bots.Any(string.IsNullOrWhiteSpace))
            {
                throw new TriviumRoutingException(
                    $"Route {Describe(route)} is scoped to an empty bot name.");
            }

            switch (route)
            {
                case FallbackRoute candidate:
                {
                    var conflictingFallback = fallbackRoutes.FirstOrDefault(
                        existing => existing.SharesScopeWith(candidate));

                    if (conflictingFallback is not null)
                    {
                        throw new TriviumRoutingException(
                            $"{Describe(conflictingFallback)} and {Describe(candidate)} " +
                            "both claim the fallback slot for the same bot.");
                    }

                    fallbackRoutes.Add(candidate);

                    break;
                }

                case DefaultRoute defaultRoute:
                {
                    if (!defaultRoutes.TryGetValue(defaultRoute.Kind, out var scopedDefaults))
                    {
                        scopedDefaults = [];
                        defaultRoutes[defaultRoute.Kind] = scopedDefaults;
                    }

                    var conflictingDefault = scopedDefaults.FirstOrDefault(
                        existing => existing.SharesScopeWith(defaultRoute));

                    if (conflictingDefault is not null)
                    {
                        throw new TriviumRoutingException(
                            $"{Describe(conflictingDefault)} and {Describe(defaultRoute)} " +
                            $"both claim the default slot for '{defaultRoute.Kind}'.");
                    }

                    scopedDefaults.Add(defaultRoute);

                    break;
                }
            }
        }

        _fallbackRoutes = [.. fallbackRoutes];
        _defaultRoutes = defaultRoutes.ToDictionary(static pair => pair.Key, static pair => pair.Value.ToArray());

        RejectOverlaps(routes);

        var templateRoutes = routes.OfType<TemplateRoute>().ToArray();

        _templateRoutesByKind = templateRoutes
            .GroupBy(static route => GetTemplateKind(route))
            .ToDictionary(
                static group => group.Key,
                static group => RankByPrecedence(group));

        _colonRoutesByKindAndSegmentCount = templateRoutes
            .Where(static route => route.Pattern.IsColonSeparated)
            .GroupBy(static route => GetTemplateKind(route))
            .ToDictionary(
                static group => group.Key,
                static group => group
                    .GroupBy(static route => route.Pattern.Segments.Length)
                    .ToDictionary(
                        static segmentGroup => segmentGroup.Key,
                        static segmentGroup => RankByPrecedence(segmentGroup)));

        var exactOrdinalRoutes = new Dictionary<UpdateKind, Dictionary<string, List<TemplateRoute>>>();
        var exactIgnoreCaseRoutes = new Dictionary<UpdateKind, Dictionary<string, List<TemplateRoute>>>();

        foreach (var route in templateRoutes)
        {
            if (route.Pattern.Parameters.Length != 0)
            {
                continue;
            }

            var kind = GetTemplateKind(route);
            var target = route.Pattern.IgnoreCase ? exactIgnoreCaseRoutes : exactOrdinalRoutes;

            if (!target.TryGetValue(kind, out var routesByText))
            {
                routesByText = new Dictionary<string, List<TemplateRoute>>(
                    route.Pattern.IgnoreCase ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

                target[kind] = routesByText;
            }

            var text = CreateCanonicalText(route.Pattern);

            if (!routesByText.TryGetValue(text, out var scopedRoutes))
            {
                scopedRoutes = [];
                routesByText[text] = scopedRoutes;
            }

            scopedRoutes.Add(route);
        }

        _exactOrdinalRoutes = exactOrdinalRoutes;
        _exactIgnoreCaseRoutes = exactIgnoreCaseRoutes;
    }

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

    internal bool TryFindDefault(
        UpdateKind kind,
        string? botName,
        [MaybeNullWhen(false)] out DefaultRoute route)
    {
        if (!_defaultRoutes.TryGetValue(kind, out var routes))
        {
            route = null;

            return false;
        }

        for (var index = 0; index < routes.Length; index++)
        {
            var candidate = routes[index];

            if (candidate.AppliesTo(botName))
            {
                route = candidate;

                return true;
            }
        }

        route = null;

        return false;
    }

    internal FallbackRoute? FindFallback(string? botName)
    {
        for (var index = 0; index < _fallbackRoutes.Length; index++)
        {
            var fallback = _fallbackRoutes[index];

            if (fallback.AppliesTo(botName))
            {
                return fallback;
            }
        }

        return null;
    }

    internal TemplateRoute[] FindTemplates(UpdateKind kind)
    {
        return _templateRoutesByKind.TryGetValue(kind, out var routes) ? routes : [];
    }

    internal TemplateRoute[] FindTemplates(UpdateKind kind, int segmentCount)
    {
        if (_colonRoutesByKindAndSegmentCount.TryGetValue(kind, out var routesBySegmentCount)
            && routesBySegmentCount.TryGetValue(segmentCount, out var routes))
        {
            return routes;
        }

        return [];
    }

    internal bool TryFindExact(
        UpdateKind kind,
        string source,
        string? botName,
        [MaybeNullWhen(false)] out TemplateRoute route)
    {
        if (TryFindScopedExact(_exactOrdinalRoutes, kind, source, botName, out route))
        {
            return true;
        }

        if (TryFindScopedExact(_exactIgnoreCaseRoutes, kind, source, botName, out route))
        {
            return true;
        }

        route = null;

        return false;
    }

    private static bool TryFindScopedExact(
        Dictionary<UpdateKind, Dictionary<string, List<TemplateRoute>>> exact,
        UpdateKind kind,
        string source,
        string? botName,
        [MaybeNullWhen(false)] out TemplateRoute route)
    {
        if (!exact.TryGetValue(kind, out var routesByText)
            || !routesByText.TryGetValue(source, out var routes))
        {
            route = null;

            return false;
        }

        for (var index = 0; index < routes.Count; index++)
        {
            var candidate = routes[index];

            if (candidate.AppliesTo(botName))
            {
                route = candidate;

                return true;
            }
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
                    || !leftRoute.SharesScopeWith(rightRoute)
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

    private static UpdateKind GetTemplateKind(TemplateRoute route)
    {
        return route.RouteKind
            ?? throw new TriviumRoutingException($"Template route {Describe(route)} has no update kind.");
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
