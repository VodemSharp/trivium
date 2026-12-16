using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Diagnostics;

/// <summary>
/// Checks the controller contract: every class that declares handlers is marked <c>[BotController]</c>, a marked class
/// has at least one handler, and a controller the container must construct is reachable and names a lifetime only when
/// it has instance handlers. Returns the controllers the service map may register.
/// </summary>
internal static class ControllerValidator
{
    internal static ImmutableArray<ControllerDeclaration> Report(
        ImmutableArray<ControllerDeclaration> controllers,
        ImmutableArray<HandlerDeclaration> handlers,
        SourceProductionContext context)
    {
        var controllersByType = controllers
            .GroupBy(static controller => controller.TypeName, StringComparer.Ordinal)
            .ToDictionary(
                static group => group.Key,
                static group => group
                    .OrderBy(static controller => controller.MarkerLocation?.SourceSpan.Start ?? 0)
                    .First(),
                StringComparer.Ordinal);

        var handlersByType = handlers
            .GroupBy(static handler => handler.ContainingType, StringComparer.Ordinal)
            .ToDictionary(
                static group => group.Key,
                static group => group
                    .OrderBy(static handler => handler.Location.SourceSpan.Start)
                    .ToArray(),
                StringComparer.Ordinal);

        var registered = ImmutableArray.CreateBuilder<ControllerDeclaration>(controllersByType.Count);
        var types = controllersByType.Keys.Union(handlersByType.Keys, StringComparer.Ordinal);

        foreach (var typeName in types.OrderBy(static name => name, StringComparer.Ordinal))
        {
            controllersByType.TryGetValue(typeName, out var controller);
            handlersByType.TryGetValue(typeName, out var typeHandlers);

            ReportType(context, typeName, controller, typeHandlers, registered);
        }

        return registered.ToImmutable();
    }

    private static void ReportType(
        SourceProductionContext context,
        string typeName,
        ControllerDeclaration? controller,
        HandlerDeclaration[]? handlers,
        ImmutableArray<ControllerDeclaration>.Builder registered)
    {
        if (controller is null || !controller.HasMarker)
        {
            var reason = handlers is null
                ? "declares [ControllerLifetime] but is not marked [BotController]"
                : "declares handlers but is not marked [BotController]";

            var location = handlers is not null ? handlers[0].Location : controller?.LifetimeLocation;

            if (location is not null)
            {
                Report(context, location, typeName, reason);
            }

            return;
        }

        var markerLocation = controller.MarkerLocation
            ?? throw new InvalidOperationException("A marked controller must have a marker location.");

        if (handlers is null)
        {
            Report(context, markerLocation, typeName, "is marked [BotController] but declares no handlers");
            return;
        }

        if (!handlers.Any(static handler => !handler.IsStatic))
        {
            if (controller.LifetimeLocation is not null)
            {
                Report(
                    context,
                    controller.LifetimeLocation,
                    typeName,
                    "declares [ControllerLifetime] but has no instance handlers");
            }

            return;
        }

        var defect = GetDefectReason(controller.Defect);

        if (defect is not null)
        {
            Report(context, markerLocation, typeName, defect);
            return;
        }

        registered.Add(controller);
    }

    private static string? GetDefectReason(ControllerDefect defect)
    {
        return defect switch
        {
            ControllerDefect.Abstract => "is marked [BotController] but is abstract",
            ControllerDefect.Generic => "is marked [BotController] but is generic",
            ControllerDefect.Inaccessible => "is marked [BotController] but is not accessible to generated code",
            _ => null
        };
    }

    private static void Report(
        SourceProductionContext context,
        Location location,
        string typeName,
        string reason)
    {
        context.ReportDiagnostic(
            Diagnostic.Create(TriviumDiagnostics.InvalidBotController, location, typeName, reason));
    }
}
