using System.Collections.Immutable;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>
/// Emits the minimal <c>AllowedUpdates</c> set for polling: one entry per routed update kind, or every kind when a
/// fallback route can answer any update. The set is deduplicated and ordered by the kind's numeric value.
/// </summary>
internal static class AllowedUpdateSetEmitter
{
    internal const string HintName = "TriviumAllowedUpdateSet.g.cs";

    internal static string Emit(ImmutableArray<HandlerDeclaration> handlers)
    {
        var kinds = SelectKinds(handlers);
        var file = new GeneratedFile();

        file.AppendLine("/// <summary>The allowed update set generated from the routed update kinds.</summary>");
        file.AppendGeneratedCodeAttribute();
        file.AppendLine("internal static class TriviumAllowedUpdateSet");
        file.AppendLine("{");
        file.AppendLine(
            "    internal static global::System.Collections.Generic.IReadOnlyList<global::Telegram.Bot.Types.Enums.UpdateType> Create()");
        file.AppendLine("    {");
        file.AppendLine("        return new global::Telegram.Bot.Types.Enums.UpdateType[]");
        file.AppendLine("        {");

        foreach (var kind in kinds)
        {
            file.Append("            global::Telegram.Bot.Types.Enums.UpdateType.");
            file.Append(kind.ToString());
            file.AppendLine(",");
        }

        file.AppendLine("        };");
        file.AppendLine("    }");
        file.AppendLine("}");

        return file.Build();
    }

    private static ImmutableArray<UpdateKind> SelectKinds(ImmutableArray<HandlerDeclaration> handlers)
    {
        if (handlers.Any(static handler => handler.Routes.Items.Any(static route => route.Kind is null)))
        {
            return [.. AllKinds()];
        }

        return
        [
            .. handlers
                .SelectMany(static handler => handler.Routes.Items)
                .Select(static route => route.Kind)
                .Where(static kind => kind is not null and not UpdateKind.Unknown)
                .Select(static kind => kind!.Value)
                .Distinct()
                .OrderBy(static kind => (int)kind)
        ];
    }

    private static IEnumerable<UpdateKind> AllKinds()
    {
        return Enum.GetValues(typeof(UpdateKind))
            .Cast<UpdateKind>()
            .Where(static kind => kind != UpdateKind.Unknown)
            .OrderBy(static kind => (int)kind);
    }
}
