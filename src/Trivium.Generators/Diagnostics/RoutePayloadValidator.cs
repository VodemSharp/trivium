using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Trivium.Generators.Handlers;
using Trivium.Generators.Routing;

namespace Trivium.Generators.Diagnostics;

/// <summary>
/// Checks the route payloads the generator can size at build time. A callback or widget query route's text is the data
/// Telegram sends back, so a fully literal route longer than 64 bytes can never arrive; a template with captures depends
/// on the value substituted at runtime and is checked there instead.
/// </summary>
internal static class RoutePayloadValidator
{
    /// <summary>Telegram's limit for callback and widget query data, in UTF-8 bytes.</summary>
    private const int MaxPayloadBytes = 64;

    internal static void Report(HandlerDeclaration handler, SourceProductionContext context)
    {
        foreach (var route in handler.Routes.Items)
        {
            if (route.Kind is not (UpdateKind.CallbackQuery or UpdateKind.WidgetQuery or UpdateKind.SharedWidgetQuery)
                || route.Template is not { } templateMetadata)
            {
                continue;
            }

            var text = templateMetadata.Text;

            if (!RouteTemplate.TryCreate(
                    text,
                    templateMetadata.IgnoreCase,
                    isColonSeparated: true,
                    out var template,
                    out _)
                || template is null
                || template.HasCaptures)
            {
                continue;
            }

            var size = Encoding.UTF8.GetByteCount(text);

            if (size <= MaxPayloadBytes)
            {
                continue;
            }

            context.ReportDiagnostic(
                Diagnostic.Create(
                    TriviumDiagnostics.RoutePayloadTooLong,
                    route.Location,
                    handler.Name,
                    size.ToString(CultureInfo.InvariantCulture)));
        }
    }
}
