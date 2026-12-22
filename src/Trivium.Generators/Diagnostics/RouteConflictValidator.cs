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
            ReportInvalidCommandMetadata(handler, context);
            ReportCommandMetadataWithoutCommandRoute(handler, context);

            foreach (var route in handler.Routes.Items.Where(static route => route.Kind != UpdateKind.Unknown))
            {
                if (route.Kind is not { } kind)
                {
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

                if (route.Template is not { } templateMetadata)
                {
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
                    templateMetadata.Text,
                    templateMetadata.IgnoreCase,
                    kind.UsesColonSeparatedTemplate(),
                    out var template,
                    out var error))
                {
                    context.ReportDiagnostic(
                        Diagnostic.Create(TriviumDiagnostics.InvalidTemplate, route.Location, handler.Name, error));

                    continue;
                }

                if (kind.IsCommandKind()
                    && !handler.CommandMetadata.Hidden
                    && !HasDefaultDescription(handler.CommandMetadata))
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

    private static void ReportInvalidCommandMetadata(HandlerDeclaration handler, SourceProductionContext context)
    {
        var metadata = handler.CommandMetadata;
        var defaultSeen = false;
        var languages = new HashSet<string>(StringComparer.Ordinal);

        foreach (var description in metadata.Descriptions.Items)
        {
            if (string.IsNullOrWhiteSpace(description.Description))
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        TriviumDiagnostics.InvalidCommandLocalization,
                        description.Location,
                        handler.Name,
                        "command description must not be empty"));
            }

            if (description.Language is null)
            {
                if (defaultSeen)
                {
                    context.ReportDiagnostic(
                        Diagnostic.Create(
                            TriviumDiagnostics.InvalidCommandLocalization,
                            description.Location,
                            handler.Name,
                            "default command description is declared more than once"));
                }

                defaultSeen = true;

                continue;
            }

            if (!IsValidLanguage(description.Language))
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        TriviumDiagnostics.InvalidCommandLocalization,
                        description.Location,
                        handler.Name,
                        $"language '{description.Language}' must be a two-letter ISO 639-1 code"));

                continue;
            }

            var language = description.Language.Trim().ToLowerInvariant();

            if (!languages.Add(language))
            {
                context.ReportDiagnostic(
                    Diagnostic.Create(
                        TriviumDiagnostics.InvalidCommandLocalization,
                        description.Location,
                        handler.Name,
                        $"language '{language}' is declared more than once"));
            }
        }

        if (metadata.Scope is { Name: null } scope)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    TriviumDiagnostics.InvalidCommandLocalization,
                    scope.Location,
                    handler.Name,
                    "scope value is not a defined BotCommandScopeType"));
        }
    }

    private static bool HasDefaultDescription(CommandMetadataDeclaration metadata)
    {
        return metadata.Descriptions.Items.Any(
            static description => description.Language is null && !string.IsNullOrWhiteSpace(description.Description));
    }

    private static void ReportCommandMetadataWithoutCommandRoute(
        HandlerDeclaration handler,
        SourceProductionContext context)
    {
        var metadata = handler.CommandMetadata;

        if (!metadata.HasAny)
        {
            return;
        }

        foreach (var route in handler.Routes.Items)
        {
            if (route.Kind is { } kind && kind.IsCommandKind() && route.Template is not null)
            {
                return;
            }
        }

        var location = metadata.Location ?? handler.Location;

        context.ReportDiagnostic(
            Diagnostic.Create(TriviumDiagnostics.CommandMetadataWithoutTemplate, location, handler.Name));
    }

    private static bool IsValidLanguage(string language)
    {
        var trimmed = language.Trim();

        return trimmed.Length is 2
            && trimmed.All(static character => character is >= 'a' and <= 'z' or >= 'A' and <= 'Z');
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
        internal HandlerDeclaration Handler { get; }
        internal RouteDeclaration Route { get; }
        internal RouteTemplate Template { get; }

        internal TemplateEntry(HandlerDeclaration handler, RouteDeclaration route, RouteTemplate template)
        {
            Handler = handler;
            Route = route;
            Template = template;
        }
    }
}
