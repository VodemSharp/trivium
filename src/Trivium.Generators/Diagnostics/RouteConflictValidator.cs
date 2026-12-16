using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Trivium.Generators.Handlers;
using Trivium.Generators.Routing;

namespace Trivium.Generators.Diagnostics;

/// <summary>Validates the route table invariants: duplicate, ambiguous, multiple default and under-described routes.</summary>
internal static class RouteConflictValidator
{
    /// <summary>Names the catch-all route in diagnostics; it has no update kind to render.</summary>
    private const string CatchAllTarget = "catch-all";

    internal static void Report(ImmutableArray<HandlerDeclaration> handlers, SourceProductionContext context)
    {
        var defaults = new Dictionary<UpdateKind, List<HandlerDeclaration>>();
        var fallbacks = new List<HandlerDeclaration>();
        var templates = new List<TemplateEntry>();

        foreach (var handler in handlers)
        {
            foreach (var route in handler.Routes.Items.Where(static route => route.Kind != UpdateKind.Unknown))
            {
                if (route.Kind is not { } kind)
                {
                    ReportCatalogMetadataWithoutTemplate(context, route, handler);

                    if (fallbacks.Any(existing => SharesScope(existing, handler)))
                    {
                        ReportMultipleDefaults(context, route, handler);
                    }
                    else
                    {
                        fallbacks.Add(handler);
                    }

                    continue;
                }

                if (route.Metadata.Text is not { } text)
                {
                    ReportCatalogMetadataWithoutTemplate(context, route, handler);

                    if (!defaults.TryGetValue(kind, out var scopedDefaults))
                    {
                        scopedDefaults = [];
                        defaults[kind] = scopedDefaults;
                    }

                    if (scopedDefaults.Any(existing => SharesScope(existing, handler)))
                    {
                        ReportMultipleDefaults(context, route, handler);
                    }
                    else
                    {
                        scopedDefaults.Add(handler);
                    }

                    continue;
                }

                if (!RouteTemplate.TryCreate(
                    text,
                    route.Metadata.IgnoreCase,
                    kind == UpdateKind.CallbackQuery,
                    out var template,
                    out var error))
                {
                    context.ReportDiagnostic(
                        Diagnostic.Create(TriviumDiagnostics.InvalidTemplate, route.Location, handler.Name, error));

                    continue;
                }

                if (kind.IsCommandKind()
                    && string.IsNullOrWhiteSpace(route.Metadata.Description)
                    && !route.Metadata.Hidden)
                {
                    context.ReportDiagnostic(
                        Diagnostic.Create(TriviumDiagnostics.MissingDescription, route.Location, handler.Name));
                }

                var parsedTemplate = template
                    ?? throw new InvalidOperationException("A validated route template cannot be null.");

                templates.Add(new TemplateEntry(handler, route, parsedTemplate));
            }
        }

        for (var leftIndex = 0; leftIndex < templates.Count; leftIndex++)
        {
            var left = templates[leftIndex];

            for (var rightIndex = leftIndex + 1; rightIndex < templates.Count; rightIndex++)
            {
                var right = templates[rightIndex];

                if (left.Route.Kind != right.Route.Kind
                    || !SharesScope(left.Handler, right.Handler)
                    || !left.Template.Overlaps(right.Template))
                {
                    continue;
                }

                var kind = GetRouteTarget(right.Route);

                if (left.Template.IsSameKey(right.Template))
                {
                    context.ReportDiagnostic(
                        Diagnostic.Create(
                            TriviumDiagnostics.DuplicateRoute,
                            right.Route.Location,
                            right.Handler.Name,
                            left.Handler.Name,
                            kind));
                }
                else
                {
                    context.ReportDiagnostic(
                        Diagnostic.Create(
                            TriviumDiagnostics.AmbiguousRoutes,
                            right.Route.Location,
                            right.Handler.Name,
                            left.Handler.Name,
                            kind));
                }
            }
        }
    }

    private static bool SharesScope(HandlerDeclaration left, HandlerDeclaration right)
    {
        if (left.Bots.Count == 0 || right.Bots.Count == 0)
        {
            return true;
        }

        return left.Bots.Items.Any(
            leftBot => right.Bots.Items.Any(
                rightBot => string.Equals(leftBot.Name, rightBot.Name, StringComparison.Ordinal)));
    }

    private static void ReportCatalogMetadataWithoutTemplate(
        SourceProductionContext context,
        RouteDeclaration route,
        HandlerDeclaration handler)
    {
        if (!route.Metadata.HasCatalogMetadata)
        {
            return;
        }

        context.ReportDiagnostic(
            Diagnostic.Create(TriviumDiagnostics.CatalogMetadataWithoutTemplate, route.Location, handler.Name));
    }

    private static void ReportMultipleDefaults(
        SourceProductionContext context,
        RouteDeclaration route,
        HandlerDeclaration handler)
    {
        context.ReportDiagnostic(
            Diagnostic.Create(
                TriviumDiagnostics.MultipleDefaults,
                route.Location,
                handler.Name,
                GetRouteTarget(route)));
    }

    /// <summary>Names what a route answers: its update kind, or the catch-all a kindless route declares.</summary>
    private static string GetRouteTarget(RouteDeclaration route)
    {
        return route.Kind is { } kind ? kind.ToString() : CatchAllTarget;
    }

    private readonly struct TemplateEntry
    {
        internal TemplateEntry(HandlerDeclaration handler, RouteDeclaration route, RouteTemplate template)
        {
            Handler = handler;
            Route = route;
            Template = template;
        }

        internal HandlerDeclaration Handler { get; }

        internal RouteDeclaration Route { get; }

        internal RouteTemplate Template { get; }
    }
}
