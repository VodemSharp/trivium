using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Diagnostics;

/// <summary>
/// Checks the shape of every <c>[CallbackData]</c> type before a codec is generated for it: partial, concrete, closed
/// and nameable by generated code.
/// </summary>
internal static class CallbackDataValidator
{
    internal static void Report(ImmutableArray<CallbackDataDeclaration> types, SourceProductionContext context)
    {
        var unique = types
            .GroupBy(static type => type.TypeName, StringComparer.Ordinal)
            .Select(static group => group.OrderBy(static type => type.Location.SourceSpan.Start).First());

        foreach (var type in unique.OrderBy(static item => item.TypeName, StringComparer.Ordinal))
        {
            var reason = GetReason(type.Defect);

            if (reason is null)
            {
                continue;
            }

            context.ReportDiagnostic(
                Diagnostic.Create(TriviumDiagnostics.InvalidCallbackData, type.Location, type.TypeName, reason));
        }
    }

    private static string? GetReason(CallbackDataDefect defect)
    {
        return defect switch
        {
            CallbackDataDefect.NotPartial => "must be declared partial",
            CallbackDataDefect.Static => "must not be static",
            CallbackDataDefect.Abstract => "must not be abstract",
            CallbackDataDefect.Generic => "must not be generic",
            CallbackDataDefect.Inaccessible => "is not accessible to generated code",
            _ => null
        };
    }
}
