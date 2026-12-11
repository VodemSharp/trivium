using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>
/// Emits the minimal <c>AllowedUpdates</c> set for polling, per bot: one entry per routed update kind whose handler
/// serves that bot, or every kind when an applicable fallback route can answer any update. The set is deduplicated and
/// ordered by the kind's numeric value.
/// </summary>
internal static class AllowedUpdateSetEmitter
{
    internal const string HintName = "TriviumAllowedUpdateSet.g.cs";

    internal static string Emit(ImmutableArray<HandlerDeclaration> handlers)
    {
        var botNames = GetBotNames(handlers);
        var file = new GeneratedFile();

        file.AppendLine("/// <summary>The allowed update set generated from the routed update kinds.</summary>");
        file.AppendGeneratedCodeAttribute();
        file.AppendLine("internal static class TriviumAllowedUpdateSet");
        file.AppendLine("{");
        file.AppendLine(
            "    internal static global::System.Collections.Generic.IReadOnlyList<global::Telegram.Bot.Types.Enums.UpdateType> Create(string botName)");
        file.AppendLine("    {");
        file.AppendLine("        global::System.ArgumentNullException.ThrowIfNull(botName);");
        file.AppendLine();

        if (botNames.Length == 0)
        {
            AppendSet(file, SelectKinds(handlers, botName: null), "        ");
        }
        else
        {
            file.AppendLine("        switch (botName)");
            file.AppendLine("        {");

            foreach (var botName in botNames)
            {
                file.Append("            case ");
                file.Append(SymbolDisplay.FormatLiteral(botName, quote: true));
                file.AppendLine(":");

                AppendSet(file, SelectKinds(handlers, botName), "                ");
                file.AppendLine();
            }

            file.AppendLine("            default:");
            AppendSet(file, SelectKinds(handlers, botName: null), "                ");
            file.AppendLine("        }");
        }

        file.AppendLine("    }");
        file.AppendLine("}");

        return file.Build();
    }

    private static void AppendSet(
        GeneratedFile file,
        ImmutableArray<UpdateKind> kinds,
        string indent)
    {
        file.Append(indent);
        file.AppendLine("return new global::Telegram.Bot.Types.Enums.UpdateType[]");
        file.Append(indent);
        file.AppendLine("{");

        foreach (var kind in kinds)
        {
            file.Append(indent);
            file.Append("    global::Telegram.Bot.Types.Enums.UpdateType.");
            file.Append(kind.ToString());
            file.AppendLine(",");
        }

        file.Append(indent);
        file.AppendLine("};");
    }

    private static ImmutableArray<string> GetBotNames(ImmutableArray<HandlerDeclaration> handlers)
    {
        return
        [
            .. handlers
                .SelectMany(static handler => handler.Bots.Items)
                .Select(static bot => bot.Name)
                .Where(static name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(static name => name, StringComparer.Ordinal)
        ];
    }

    private static ImmutableArray<UpdateKind> SelectKinds(
        ImmutableArray<HandlerDeclaration> handlers,
        string? botName)
    {
        var applicable = handlers.Where(handler => handler.Serves(botName)).ToArray();

        if (applicable.Any(static handler => handler.Routes.Items.Any(static route => route.Kind is null)))
        {
            return [.. AllKinds()];
        }

        return
        [
            .. applicable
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
