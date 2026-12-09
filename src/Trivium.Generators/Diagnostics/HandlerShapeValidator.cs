using Microsoft.CodeAnalysis;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Diagnostics;

/// <summary>Validates a handler against the closed signature set and reports the diagnostics.</summary>
internal static class HandlerShapeValidator
{
    internal static void Report(HandlerDeclaration handler, SourceProductionContext context)
    {
        foreach (var route in handler.Routes.Items.Where(static route => route.Kind == UpdateKind.Unknown))
        {
            context.ReportDiagnostic(
                Diagnostic.Create(TriviumDiagnostics.UnknownKind, route.Location, handler.Name));
        }

        if (!handler.ReturnsSupportedType)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(
                    TriviumDiagnostics.UnsupportedReturnType,
                    handler.Location,
                    handler.Name,
                    handler.ReturnTypeName));
        }

        if (!handler.IsAccessible)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(TriviumDiagnostics.InaccessibleHandler, handler.Location, handler.Name));
        }

        if (handler.IsGeneric)
        {
            context.ReportDiagnostic(
                Diagnostic.Create(TriviumDiagnostics.GenericHandler, handler.Location, handler.Name));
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
                ReportUnsupported(context, handler, parameter, "ref, out and params parameters are not supported");

                continue;
            }

            switch (parameter.Slot)
            {
                case ParameterSlot.Context:
                {
                    contextParameters++;

                    if (contextParameters > 1)
                    {
                        ReportUnsupported(context, handler, parameter, "only one TriviumContext parameter is allowed");
                    }

                    break;
                }

                case ParameterSlot.CancellationToken:
                {
                    cancellationTokens++;

                    if (cancellationTokens > 1)
                    {
                        context.ReportDiagnostic(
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
                            context,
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
                        ReportUnsupported(context, handler, parameter, "only one [CallbackData] parameter is allowed");
                    }
                    else if (!onlyCallbackRoutes)
                    {
                        ReportUnsupported(
                            context,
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
                        ReportUnsupported(context, handler, parameter, "only one payload parameter is allowed");
                    }
                    else if (!parameter.MatchesEveryRoutePayload)
                    {
                        ReportUnsupported(
                            context,
                            handler,
                            parameter,
                            "the payload type must match every route on the handler");
                    }

                    break;
                }

                case ParameterSlot.Unsupported:
                {
                    ReportUnsupported(
                        context,
                        handler,
                        parameter,
                        "use TriviumContext, the typed payload, CancellationToken, CommandArguments or a [CallbackData] payload");

                    break;
                }

                default:
                {
                    ReportUnsupported(context, handler, parameter, "the parameter slot is not recognized");

                    break;
                }
            }
        }
    }

    private static bool AreOnlyCallbackRoutes(EquatableArray<RouteDeclaration> routes)
    {
        return routes.Count > 0
            && routes.Items.All(static route => route.Kind == UpdateKind.CallbackQuery);
    }

    private static void ReportUnsupported(
        SourceProductionContext context,
        HandlerDeclaration handler,
        ParameterDeclaration parameter,
        string reason)
    {
        context.ReportDiagnostic(
            Diagnostic.Create(
                TriviumDiagnostics.UnsupportedParameter,
                parameter.Location,
                parameter.Name,
                handler.Name,
                reason));
    }
}
