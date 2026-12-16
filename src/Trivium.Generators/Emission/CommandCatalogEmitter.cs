using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>
/// Emits the command catalog advertised through <c>SetMyCommands</c> for one bot: the user-message routes whose template
/// starts with a valid command, that are not hidden, that declare a description and whose scope serves that bot. A
/// command advertised twice is listed once, and the catalog is ordered by the route's catalog order.
/// </summary>
internal static class CommandCatalogEmitter
{
    internal const string HintName = "TriviumCommandCatalog.g.cs";

    internal static string Emit(ImmutableArray<HandlerDeclaration> handlers)
    {
        var botNames = GetBotNames(handlers);
        var file = new GeneratedFile();

        file.AppendLine("/// <summary>The command catalog generated from the advertised message commands.</summary>");
        file.AppendGeneratedCodeAttribute();
        file.AppendLine("internal static class TriviumCommandCatalog");
        file.AppendLine("{");
        file.AppendLine(
            "    internal static global::System.Collections.Generic.IReadOnlyList<global::Telegram.Bot.Types.BotCommand> Create(string botName)");
        file.AppendLine("    {");
        file.AppendLine("        global::System.ArgumentNullException.ThrowIfNull(botName);");
        file.AppendLine();

        if (botNames.Length == 0)
        {
            AppendCommands(file, SelectCommands(handlers, botName: null), "        ");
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

                AppendCommands(file, SelectCommands(handlers, botName), "                ");
                file.AppendLine();
            }

            file.AppendLine("            default:");
            AppendCommands(file, SelectCommands(handlers, botName: null), "                ");
            file.AppendLine("        }");
        }

        file.AppendLine("    }");
        file.AppendLine("}");

        return file.Build();
    }

    private static void AppendCommands(
        GeneratedFile file,
        ImmutableArray<CommandCatalogEntry> commands,
        string indent)
    {
        file.Append(indent);
        file.AppendLine("return new global::Telegram.Bot.Types.BotCommand[]");
        file.Append(indent);
        file.AppendLine("{");

        foreach (var command in commands)
        {
            file.Append(indent);
            file.Append("    new global::Telegram.Bot.Types.BotCommand(");
            file.Append(SymbolDisplay.FormatLiteral(command.Command, quote: true));
            file.Append(", ");
            file.Append(SymbolDisplay.FormatLiteral(command.Description, quote: true));
            file.AppendLine("),");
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

    private static ImmutableArray<CommandCatalogEntry> SelectCommands(
        ImmutableArray<HandlerDeclaration> handlers,
        string? botName)
    {
        var candidates = ImmutableArray.CreateBuilder<CommandCatalogEntry>();

        foreach (var handler in handlers)
        {
            if (!handler.Serves(botName))
            {
                continue;
            }

            foreach (var route in handler.Routes.Items)
            {
                if (!TryGetCommand(route, out var command, out var description)
                    || route.Metadata.Text is not { } text
                    || route.Kind is not { } kind)
                {
                    continue;
                }

                candidates.Add(
                    new CommandCatalogEntry(
                        command,
                        description,
                        route.Metadata.Order,
                        handler.Name,
                        text,
                        kind));
            }
        }

        return
        [
            .. candidates
                .GroupBy(static entry => entry.Command, StringComparer.Ordinal)
                .Select(static group => group
                    .OrderBy(static entry => entry.Order)
                    .ThenBy(static entry => entry.HandlerName, StringComparer.Ordinal)
                    .ThenBy(static entry => entry.Text, StringComparer.Ordinal)
                    .ThenBy(static entry => (int)entry.Kind)
                    .First())
                .OrderBy(static entry => entry.Order)
                .ThenBy(static entry => entry.Command, StringComparer.Ordinal)
        ];
    }

    private static bool TryGetCommand(RouteDeclaration route, out string command, out string description)
    {
        command = string.Empty;
        description = string.Empty;

        if (route.Kind is not { } kind || !kind.IsCommandKind() || route.Metadata.Hidden)
        {
            return false;
        }

        if (route.Metadata.Text is not { } text || !text.StartsWith("/", StringComparison.Ordinal))
        {
            return false;
        }

        var segments = text.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0 || !IsValidCommand(segments[0], out var name))
        {
            return false;
        }

        if (route.Metadata.Description is not { } value || string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        command = name;
        description = value;

        return true;
    }

    private static bool IsValidCommand(string segment, out string command)
    {
        command = string.Empty;

        if (segment.Length is < 2 or > 33 || segment[0] != '/')
        {
            return false;
        }

        for (var index = 1; index < segment.Length; index++)
        {
            var character = segment[index];

            if (character is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '_'))
            {
                return false;
            }
        }

        command = segment.Substring(1);

        return true;
    }

    private sealed class CommandCatalogEntry
    {
        internal CommandCatalogEntry(
            string command,
            string description,
            int order,
            string handlerName,
            string text,
            UpdateKind kind)
        {
            Command = command;
            Description = description;
            Order = order;
            HandlerName = handlerName;
            Text = text;
            Kind = kind;
        }

        internal string Command { get; }

        internal string Description { get; }

        internal int Order { get; }

        internal string HandlerName { get; }

        internal string Text { get; }

        internal UpdateKind Kind { get; }
    }
}
