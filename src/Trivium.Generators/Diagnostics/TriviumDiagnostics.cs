using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Diagnostics;

/// <summary>The generator's compile-time diagnostics.</summary>
internal static class TriviumDiagnostics
{
    private const string UnsupportedReturnTypeId = "TRIVIUM0004";
    private const string UnsupportedParameterId = "TRIVIUM0005";
    private const string UnknownKindId = "TRIVIUM0008";
    private const string MultipleCancellationTokensId = "TRIVIUM0012";
    private const string InaccessibleHandlerId = "TRIVIUM0013";
    private const string GenericHandlerId = "TRIVIUM0014";

    private const string Category = "Trivium.Routing";

    public static readonly DiagnosticDescriptor UnsupportedReturnType = new(
        UnsupportedReturnTypeId,
        "Unsupported handler return type",
        "Handler '{0}' returns '{1}'; return Task, Task<T>, ValueTask or ValueTask<T>",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A handler returns Task, Task<T>, ValueTask or ValueTask<T>; void and other types are rejected.");

    public static readonly DiagnosticDescriptor UnsupportedParameter = new(
        UnsupportedParameterId,
        "Unsupported handler parameter",
        "Parameter '{0}' of handler '{1}' is not supported: {2}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "A handler takes TriviumContext, the typed payload, CancellationToken, CommandArguments or a [CallbackData] payload, at most once per slot.");

    public static readonly DiagnosticDescriptor UnknownKind = new(
        UnknownKindId,
        "Route targets UpdateKind.Unknown",
        "Handler '{0}' targets UpdateKind.Unknown; drop the kind to declare the catch-all or name a real kind",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "UpdateKind.Unknown is the absence of a payload, so it cannot be the target of a route.");

    public static readonly DiagnosticDescriptor MultipleCancellationTokens = new(
        MultipleCancellationTokensId,
        "More than one CancellationToken parameter",
        "Handler '{0}' declares more than one CancellationToken parameter",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A handler declares at most one CancellationToken.");

    public static readonly DiagnosticDescriptor InaccessibleHandler = new(
        InaccessibleHandlerId,
        "Handler is not accessible to generated code",
        "Handler '{0}' is not accessible to generated code; make the method and its containing types public or internal",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "Generated code lives in the same assembly, so internal is enough unless the method or a containing type is private or file-local.");

    public static readonly DiagnosticDescriptor GenericHandler = new(
        GenericHandlerId,
        "Handler method is generic",
        "Handler '{0}' must not be generic; the generator cannot choose its type arguments",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The closed handler signature set does not include generic methods.");
}
