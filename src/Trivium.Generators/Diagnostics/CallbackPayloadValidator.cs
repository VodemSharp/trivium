using System.Globalization;
using System.Text;
using Microsoft.CodeAnalysis;
using Trivium.Generators.Handlers;
using Trivium.Generators.Routing;

namespace Trivium.Generators.Diagnostics;

/// <summary>
/// Checks the callback payloads the generator can size at build time. A callback route's text is the data Telegram sends
/// back, so a fully literal route longer than 64 bytes can never receive a tap; a template with captures depends on the
/// value substituted at runtime and is checked there instead.
/// </summary>
internal static class CallbackPayloadValidator
{
    /// <summary>Telegram's limit for callback data, in UTF-8 bytes.</summary>
    private const int MaxPayloadBytes = 64;

    internal static void Report(HandlerDeclaration handler, SourceProductionContext context)
    {
        foreach (var route in handler.Routes.Items)
        {
            if (route.Kind != UpdateKind.CallbackQuery || route.Template is not { } templateMetadata)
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
                    TriviumDiagnostics.CallbackPayloadTooLong,
                    route.Location,
                    handler.Name,
                    size.ToString(CultureInfo.InvariantCulture)));
        }
    }
}
