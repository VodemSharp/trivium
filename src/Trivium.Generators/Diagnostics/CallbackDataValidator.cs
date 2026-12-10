using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Diagnostics;

/// <summary>
/// Checks the shape of every <c>[CallbackData]</c> type before a codec is generated for it: partial, concrete, closed
/// and nameable by generated code.
/// </summary>
internal static class CallbackDataValidator
{
    internal static ImmutableArray<CallbackDataDeclaration> Report(
        ImmutableArray<CallbackDataDeclaration> types,
        SourceProductionContext context)
    {
        var unique = types
            .GroupBy(static type => type.TypeName, StringComparer.Ordinal)
            .Select(static group => group.OrderBy(static type => type.Location.SourceSpan.Start).First())
            .OrderBy(static type => type.TypeName, StringComparer.Ordinal)
            .ToArray();

        var valid = ImmutableArray.CreateBuilder<CallbackDataDeclaration>(unique.Length);

        foreach (var type in unique)
        {
            var reason = GetReason(type);

            if (reason is null)
            {
                valid.Add(type);

                continue;
            }

            context.ReportDiagnostic(
                Diagnostic.Create(TriviumDiagnostics.InvalidCallbackData, type.Location, type.TypeName, reason));
        }

        return valid.ToImmutable();
    }

    private static string? GetReason(CallbackDataDeclaration type)
    {
        return type.Defect switch
        {
            CallbackDataDefect.None => null,
            CallbackDataDefect.NotPartial => "must be declared partial",
            CallbackDataDefect.Static => "must not be static",
            CallbackDataDefect.Abstract => "must not be abstract",
            CallbackDataDefect.Generic => "must not be generic",
            CallbackDataDefect.Inaccessible => "is not accessible to generated code",
            CallbackDataDefect.NoUsableConstructor =>
                "must declare a primary record constructor or a parameterless constructor",
            CallbackDataDefect.UnsupportedMember => type.Detail ?? "has an unsupported shape",
            CallbackDataDefect.InvalidVersion => CreateInvalidVersionReason(type.Version),
            _ => "has an unsupported shape"
        };
    }

    private static string CreateInvalidVersionReason(int version)
    {
        return "must declare a version of at least 1 (currently "
               + version.ToString(CultureInfo.InvariantCulture)
               + ")";
    }
}
