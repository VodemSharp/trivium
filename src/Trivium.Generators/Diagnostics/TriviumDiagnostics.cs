using Microsoft.CodeAnalysis;

namespace Trivium.Generators.Diagnostics;

/// <summary>The generator's compile-time diagnostics.</summary>
internal static class TriviumDiagnostics
{
    private const string DuplicateRouteId = "TRIVIUM0001";
    private const string AmbiguousRoutesId = "TRIVIUM0002";
    private const string MultipleDefaultsId = "TRIVIUM0003";
    private const string UnsupportedReturnTypeId = "TRIVIUM0004";
    private const string UnsupportedParameterId = "TRIVIUM0005";
    private const string InvalidCallbackDataId = "TRIVIUM0006";
    private const string CallbackPayloadTooLongId = "TRIVIUM0007";
    private const string UnknownKindId = "TRIVIUM0008";
    private const string MixedStaticAndInstanceHandlersId = "TRIVIUM0009";
    private const string MissingDescriptionId = "TRIVIUM0010";
    private const string InvalidBotNameId = "TRIVIUM0011";
    private const string MultipleCancellationTokensId = "TRIVIUM0012";
    private const string InaccessibleHandlerId = "TRIVIUM0013";
    private const string GenericHandlerId = "TRIVIUM0014";
    private const string InvalidTemplateId = "TRIVIUM0015";
    private const string InvalidBotControllerId = "TRIVIUM0016";
    private const string CommandMetadataWithoutTemplateId = "TRIVIUM0017";
    private const string InvalidCommandLocalizationId = "TRIVIUM0018";
    private const string Category = "Trivium.Routing";

    public static readonly DiagnosticDescriptor DuplicateRoute = new(
        DuplicateRouteId,
        "Duplicate route",
        "Route '{0}' duplicates route '{1}' for update kind '{2}'",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Two routes with the same canonical template and case handling would compete for the same updates.");

    public static readonly DiagnosticDescriptor AmbiguousRoutes = new(
        AmbiguousRoutesId,
        "Ambiguous routes",
        "Routes '{0}' and '{1}' can both match a '{2}' update",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "Templates with the same specificity must not overlap; make one more specific or merge the handlers.");

    public static readonly DiagnosticDescriptor MultipleDefaults = new(
        MultipleDefaultsId,
        "Multiple default routes",
        "Route '{0}' is another default route for '{1}'",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A kind and a catch-all each have one default route.");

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

    public static readonly DiagnosticDescriptor InvalidCallbackData = new(
        InvalidCallbackDataId,
        "Invalid callback data type",
        "Callback data type '{0}' {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "A [CallbackData] type is a partial, non-static, non-abstract, non-generic class or record that generated code can name.");

    public static readonly DiagnosticDescriptor CallbackPayloadTooLong = new(
        CallbackPayloadTooLongId,
        "Callback payload is longer than 64 bytes",
        "Route '{0}' has a callback payload of {1} bytes; callback data must fit in 64 bytes",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "Telegram rejects callback data longer than 64 bytes. Only literal payloads can be sized at build time; parameterized payloads are checked at runtime.");

    public static readonly DiagnosticDescriptor UnknownKind = new(
        UnknownKindId,
        "Route targets UpdateKind.Unknown",
        "Handler '{0}' targets UpdateKind.Unknown; drop the kind to declare the catch-all or name a real kind",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "UpdateKind.Unknown is the absence of a payload, so it cannot be the target of a route.");

    public static readonly DiagnosticDescriptor MixedStaticAndInstanceHandlers = new(
        MixedStaticAndInstanceHandlersId,
        "Handler class mixes static and instance handlers",
        "Handler class '{0}' mixes static and instance handlers; make every handler static or every handler an instance method",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "A handler class is registered as one unit: static handlers are called directly, instance handlers through a scoped instance. Mixing both leaves the lifetime ambiguous.");

    public static readonly DiagnosticDescriptor MissingDescription = new(
        MissingDescriptionId,
        "Route has no description",
        "Route '{0}' has no description; add [CommandDescription] or mark it [CommandHidden]",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "Generated command manifests need a default description unless the command is intentionally hidden.");

    public static readonly DiagnosticDescriptor InvalidBotName = new(
        InvalidBotNameId,
        "Invalid bot name",
        "Handler '{0}' is scoped to an invalid bot name '{1}'",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "A bot name must be non-empty; it matches the name the application registers with AddBot.");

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

    public static readonly DiagnosticDescriptor InvalidTemplate = new(
        InvalidTemplateId,
        "Invalid route template",
        "Route '{0}' has an invalid template: {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: "The template must be non-empty, use whole-segment captures and contain at least one literal segment.");

    public static readonly DiagnosticDescriptor InvalidBotController = new(
        InvalidBotControllerId,
        "Invalid bot controller",
        "Handler class '{0}' {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "Every class that declares route handlers is marked [BotController]. A marked class declares at least one handler; a controller with instance handlers must be constructible and accessible, and [ControllerLifetime] applies only to it.");

    public static readonly DiagnosticDescriptor CommandMetadataWithoutTemplate = new(
        CommandMetadataWithoutTemplateId,
        "Command metadata without a template",
        "Handler '{0}' sets command metadata but has no command template; the metadata is ignored",
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description:
            "CommandDescription, CommandOrder, CommandHidden, CommandScope and CommandEphemeral describe an advertised command. A command attribute without text declares the kind's default route, which the manifest never advertises.");

    public static readonly DiagnosticDescriptor InvalidCommandLocalization = new(
        InvalidCommandLocalizationId,
        "Invalid command localization",
        "Handler '{0}' has invalid command metadata: {1}",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description:
            "A command description needs non-empty text, a non-default language must be a two-letter ISO 639-1 code, each language can be declared only once, and a scope must be a defined BotCommandScopeType.");
}
