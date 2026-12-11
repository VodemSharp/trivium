using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Diagnostics;

/// <summary>Validates a handler against the closed signature set and reports the diagnostics.</summary>
internal static class HandlerShapeValidator
{
    /// <summary>
    /// Reports one diagnostic per class that declares both static and instance handlers: the generator cannot pick one
    /// lifetime for such a class, so the build fails before the routes reach a table. The diagnostic sits on the class's
    /// first handler in source order, so it does not depend on the order the compiler visits the methods.
    /// </summary>
    internal static void ReportMixedStaticAndInstanceHandlers(
        ImmutableArray<HandlerDeclaration> handlers,
        SourceProductionContext context)
    {
        var classes = handlers
            .GroupBy(static handler => handler.ContainingType, StringComparer.Ordinal)
            .OrderBy(static classHandlers => classHandlers.Key, StringComparer.Ordinal);

        foreach (var handlerClass in classes)
        {
            var ordered = handlerClass.OrderBy(static handler => handler.Location.SourceSpan.Start).ToArray();
            var hasStatic = ordered.Any(static handler => handler.IsStatic);
            var hasInstance = ordered.Any(static handler => !handler.IsStatic);

            if (!hasStatic || !hasInstance)
            {
                continue;
            }

            context.ReportDiagnostic(
                Diagnostic.Create(
                    TriviumDiagnostics.MixedStaticAndInstanceHandlers,
                    ordered[0].Location,
                    handlerClass.Key));
        }
    }

    internal static HandlerShapeValidation Validate(HandlerDeclaration handler)
    {
        var diagnostics = ImmutableArray.CreateBuilder<Diagnostic>();

        foreach (var route in handler.Routes.Items.Where(static route => route.Kind == UpdateKind.Unknown))
        {
            diagnostics.Add(Diagnostic.Create(TriviumDiagnostics.UnknownKind, route.Location, handler.Name));
        }

        if (!handler.ReturnsSupportedType)
        {
            diagnostics.Add(
                Diagnostic.Create(
                    TriviumDiagnostics.UnsupportedReturnType,
                    handler.Location,
                    handler.Name,
                    handler.ReturnTypeName));
        }

        if (!handler.IsAccessible)
        {
            diagnostics.Add(Diagnostic.Create(TriviumDiagnostics.InaccessibleHandler, handler.Location, handler.Name));
        }

        if (handler.IsGeneric)
        {
            diagnostics.Add(Diagnostic.Create(TriviumDiagnostics.GenericHandler, handler.Location, handler.Name));
        }

        foreach (var bot in handler.Bots.Items.Where(static bot => string.IsNullOrWhiteSpace(bot.Name)))
        {
            diagnostics.Add(
                Diagnostic.Create(TriviumDiagnostics.InvalidBotName, bot.Location, handler.Name, bot.Name));
        }

        var contextParameters = 0;
        var argumentsParameters = 0;
        var callbackDataParameters = 0;
        var payloadParameters = 0;
        var cancellationTokens = 0;
        var onlyCallbackRoutes = AreOnlyCallbackRoutes(handler.Routes);

        foreach (var parameter in handler.Parameters.Items)
        {
            if (!parameter.IsByValue)
            {
                ReportUnsupported(diagnostics, handler, parameter, "ref, out and params parameters are not supported");

                continue;
            }

            switch (parameter.Slot)
            {
                case ParameterSlot.Context:
                {
                    contextParameters++;

                    if (contextParameters > 1)
                    {
                        ReportUnsupported(
                            diagnostics,
                            handler,
                            parameter,
                            "only one TriviumContext parameter is allowed");
                    }

                    break;
                }

                case ParameterSlot.CancellationToken:
                {
                    cancellationTokens++;

                    if (cancellationTokens > 1)
                    {
                        diagnostics.Add(
                            Diagnostic.Create(
                                TriviumDiagnostics.MultipleCancellationTokens,
                                parameter.Location,
                                handler.Name));
                    }

                    break;
                }

                case ParameterSlot.Arguments:
                {
                    argumentsParameters++;

                    if (argumentsParameters > 1)
                    {
                        ReportUnsupported(
                            diagnostics,
                            handler,
                            parameter,
                            "only one CommandArguments parameter is allowed");
                    }

                    break;
                }

                case ParameterSlot.CallbackData:
                {
                    callbackDataParameters++;

                    if (callbackDataParameters > 1)
                    {
                        ReportUnsupported(
                            diagnostics,
                            handler,
                            parameter,
                            "only one [CallbackData] parameter is allowed");
                    }
                    else if (!onlyCallbackRoutes)
                    {
                        ReportUnsupported(
                            diagnostics,
                            handler,
                            parameter,
                            "[CallbackData] payloads are only supported on callback routes");
                    }

                    break;
                }

                case ParameterSlot.Payload:
                {
                    payloadParameters++;

                    if (payloadParameters > 1)
                    {
                        ReportUnsupported(diagnostics, handler, parameter, "only one payload parameter is allowed");
                    }
                    else if (!parameter.MatchesEveryRoutePayload)
                    {
                        ReportUnsupported(
                            diagnostics,
                            handler,
                            parameter,
                            "the payload type must match every route on the handler");
                    }

                    break;
                }

                case ParameterSlot.Unsupported:
                {
                    ReportUnsupported(
                        diagnostics,
                        handler,
                        parameter,
                        "use TriviumContext, the typed payload, CancellationToken, CommandArguments or a [CallbackData] payload");

                    break;
                }

                default:
                {
                    ReportUnsupported(diagnostics, handler, parameter, "the parameter slot is not recognized");

                    break;
                }
            }
        }

        return new HandlerShapeValidation(handler, diagnostics.ToImmutable());
    }

    private static bool AreOnlyCallbackRoutes(EquatableArray<RouteDeclaration> routes)
    {
        return routes.Count > 0
            && routes.Items.All(static route => route.Kind == UpdateKind.CallbackQuery);
    }

    private static void ReportUnsupported(
        ImmutableArray<Diagnostic>.Builder diagnostics,
        HandlerDeclaration handler,
        ParameterDeclaration parameter,
        string reason)
    {
        diagnostics.Add(
            Diagnostic.Create(
                TriviumDiagnostics.UnsupportedParameter,
                parameter.Location,
                parameter.Name,
                handler.Name,
                reason));
    }
}
