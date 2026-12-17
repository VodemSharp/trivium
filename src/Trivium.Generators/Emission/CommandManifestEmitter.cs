using System.Collections.Immutable;
using Microsoft.CodeAnalysis.CSharp;
using Trivium.Generators.Handlers;

namespace Trivium.Generators.Emission;

/// <summary>
/// Emits the command manifest advertised through <c>SetMyCommands</c> for one bot: the user-message routes whose template
/// starts with a valid command, their granular command metadata (descriptions, translations, order, hidden, scope and
/// ephemeral), grouped per bot. A command is listed once per command, scope and language.
/// </summary>
internal static class CommandManifestEmitter
{
    internal const string HintName = "TriviumCommandManifest.g.cs";

    internal static string Emit(ImmutableArray<HandlerDeclaration> handlers)
    {
        var botNames = GetBotNames(handlers);
        var file = new GeneratedFile();

        file.AppendLine("/// <summary>The command manifest generated from the advertised message commands.</summary>");
        file.AppendGeneratedCodeAttribute();
        file.AppendLine("internal static class TriviumCommandManifest");
        file.AppendLine("{");
        file.AppendLine(
            "    internal static global::System.Collections.Generic.IReadOnlyList<global::Trivium.Routing.CommandManifestEntry> Create(string botName)");
        file.AppendLine("    {");
        file.AppendLine("        global::System.ArgumentNullException.ThrowIfNull(botName);");
        file.AppendLine();

        if (botNames.Length == 0)
        {
            AppendEntries(file, SelectEntries(handlers, botName: null), "        ");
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

                AppendEntries(file, SelectEntries(handlers, botName), "                ");
                file.AppendLine();
            }

            file.AppendLine("            default:");
            AppendEntries(file, SelectEntries(handlers, botName: null), "                ");
            file.AppendLine("        }");
        }

        file.AppendLine("    }");
        file.AppendLine();
        file.AppendLine(
            "    internal static global::System.Collections.Generic.IReadOnlyList<global::Telegram.Bot.Types.BotCommand> CreateCommands(string botName)");
        file.AppendLine("    {");
        file.AppendLine("        var entries = Create(botName);");
        file.AppendLine(
            "        var commands = new global::System.Collections.Generic.List<global::Telegram.Bot.Types.BotCommand>(entries.Count);");
        file.AppendLine();
        file.AppendLine("        for (var index = 0; index < entries.Count; index++)");
        file.AppendLine("        {");
        file.AppendLine("            var entry = entries[index];");
        file.AppendLine();
        file.AppendLine("            if (entry.Hidden || entry.Language is not null ||");
        file.AppendLine("                entry.Description is not { } description)");
        file.AppendLine("            {");
        file.AppendLine("                continue;");
        file.AppendLine("            }");
        file.AppendLine();
        file.AppendLine("            var command = new global::Telegram.Bot.Types.BotCommand(");
        file.AppendLine("                entry.Command, description);");
        file.AppendLine();
        file.AppendLine("            if (entry.Ephemeral)");
        file.AppendLine("            {");
        file.AppendLine("                command.IsEphemeral = true;");
        file.AppendLine("            }");
        file.AppendLine();
        file.AppendLine("            commands.Add(command);");
        file.AppendLine("        }");
        file.AppendLine();
        file.AppendLine("        return commands;");
        file.AppendLine("    }");
        file.AppendLine("}");

        return file.Build();
    }

    private static void AppendEntries(
        GeneratedFile file,
        ImmutableArray<CommandManifestEntry> commands,
        string indent)
    {
        file.Append(indent);
        file.AppendLine("return new global::Trivium.Routing.CommandManifestEntry[]");
        file.Append(indent);
        file.AppendLine("{");

        foreach (var command in commands)
        {
            file.Append(indent);
            file.AppendLine("    new global::Trivium.Routing.CommandManifestEntry(");
            file.Append(indent);
            file.Append("        command: ");
            file.Append(SymbolDisplay.FormatLiteral(command.Command, quote: true));
            file.AppendLine(",");
            file.Append(indent);
            file.Append("        description: ");
            file.Append(command.Description is null
                ? "null"
                : SymbolDisplay.FormatLiteral(command.Description, quote: true));
            file.AppendLine(",");
            file.Append(indent);
            file.Append("        scope: ");
            file.Append(command.ScopeName is null
                ? "null"
                : $"global::Telegram.Bot.Types.Enums.BotCommandScopeType.{command.ScopeName}");
            file.AppendLine(",");
            file.Append(indent);
            file.Append("        language: ");
            file.Append(command.Language is null
                ? "null"
                : SymbolDisplay.FormatLiteral(command.Language, quote: true));
            file.AppendLine(",");
            file.Append(indent);
            file.Append("        hidden: ");
            file.Append(command.Hidden ? "true" : "false");
            file.AppendLine(",");
            file.Append(indent);
            file.Append("        ephemeral: ");
            file.Append(command.Ephemeral ? "true" : "false");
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

    private static ImmutableArray<CommandManifestEntry> SelectEntries(
        ImmutableArray<HandlerDeclaration> handlers,
        string? botName)
    {
        var candidates = ImmutableArray.CreateBuilder<CommandManifestEntry>();

        foreach (var handler in handlers)
        {
            if (!handler.Serves(botName))
            {
                continue;
            }

            var metadata = handler.CommandMetadata;

            foreach (var route in handler.Routes.Items)
            {
                if (!TryGetCommand(route, out var command)
                    || route.Template is not { } template
                    || route.Kind is not { } kind)
                {
                    continue;
                }

                var text = template.Text;
                var defaultDescription = GetDefaultDescription(metadata);

                if (!metadata.Hidden && defaultDescription is null)
                {
                    continue;
                }

                var order = metadata.Order ?? 0;
                var scopeName = metadata.Scope?.Name;

                candidates.Add(
                    new CommandManifestEntry(
                        command,
                        defaultDescription,
                        language: null,
                        order,
                        scopeName,
                        metadata.Hidden,
                        metadata.Ephemeral,
                        handler.Name,
                        text,
                        kind));

                var descriptions = metadata.Descriptions.Items
                    .Select(description => CreateTranslationEntry(
                        command,
                        metadata,
                        description,
                        order,
                        scopeName,
                        handler.Name,
                        text,
                        kind))
                    .OfType<CommandManifestEntry>();

                candidates.AddRange(descriptions);
            }
        }

        return
        [
            .. candidates
                .GroupBy(static entry => new CommandManifestKey(
                    entry.Command,
                    entry.Language ?? string.Empty,
                    entry.ScopeName))
                .Select(static group => group
                    .OrderBy(static entry => entry.Order)
                    .ThenBy(static entry => entry.HandlerName, StringComparer.Ordinal)
                    .ThenBy(static entry => entry.Text, StringComparer.Ordinal)
                    .ThenBy(static entry => (int)entry.Kind)
                    .First())
                .OrderBy(static entry => entry.Order)
                .ThenBy(static entry => entry.Command, StringComparer.Ordinal)
                .ThenBy(static entry => entry.Language ?? string.Empty, StringComparer.Ordinal)
                .ThenBy(static entry => entry.ScopeName ?? string.Empty, StringComparer.Ordinal)
                .ThenBy(static entry => entry.HandlerName, StringComparer.Ordinal)
        ];
    }

    private static CommandManifestEntry? CreateTranslationEntry(
        string command,
        CommandMetadataDeclaration metadata,
        CommandDescriptionDeclaration description,
        int order,
        string? scopeName,
        string handlerName,
        string text,
        UpdateKind kind)
    {
        if (description.Language is not { } language
            || string.IsNullOrWhiteSpace(description.Description)
            || !IsValidLanguage(language))
        {
            return null;
        }

        return new CommandManifestEntry(
            command,
            description.Description,
            language.Trim().ToLowerInvariant(),
            order,
            scopeName,
            metadata.Hidden,
            metadata.Ephemeral,
            handlerName,
            text,
            kind);
    }

    private static string? GetDefaultDescription(CommandMetadataDeclaration metadata)
    {
        var description = metadata.Descriptions.Items.FirstOrDefault(
            static description => description.Language is null && !string.IsNullOrWhiteSpace(description.Description));

        return description?.Description;
    }

    private static bool TryGetCommand(RouteDeclaration route, out string command)
    {
        command = string.Empty;

        if (route.Kind is not { } kind || !kind.IsCommandKind())
        {
            return false;
        }

        if (route.Template is not { } template || !template.Text.StartsWith("/", StringComparison.Ordinal))
        {
            return false;
        }

        var text = template.Text;

        var segments = text.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0 || !IsValidCommand(segments[0], out var name))
        {
            return false;
        }

        command = name;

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

    private static bool IsValidLanguage(string language)
    {
        var trimmed = language.Trim();

        return trimmed.Length is 2
            && trimmed.All(static character => character is >= 'a' and <= 'z' or >= 'A' and <= 'Z');
    }

    private readonly struct CommandManifestKey : IEquatable<CommandManifestKey>
    {
        private readonly string _command;
        private readonly string _language;
        private readonly string _scopeName;

        internal CommandManifestKey(string command, string language, string? scopeName)
        {
            _command = command;
            _language = language;
            _scopeName = scopeName ?? string.Empty;
        }

        public bool Equals(CommandManifestKey other)
        {
            return string.Equals(_command, other._command, StringComparison.Ordinal)
                && string.Equals(_language, other._language, StringComparison.Ordinal)
                && string.Equals(_scopeName, other._scopeName, StringComparison.Ordinal);
        }

        public override bool Equals(object? obj)
        {
            return obj is CommandManifestKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            var hash = StringComparer.Ordinal.GetHashCode(_command);

            hash = (hash * 397) ^ StringComparer.Ordinal.GetHashCode(_language);

            return (hash * 397) ^ StringComparer.Ordinal.GetHashCode(_scopeName);
        }
    }

    private sealed class CommandManifestEntry
    {
        internal string Command { get; }
        internal string? Description { get; }
        internal string? Language { get; }
        internal int Order { get; }
        internal string? ScopeName { get; }
        internal bool Hidden { get; }
        internal bool Ephemeral { get; }
        internal string HandlerName { get; }
        internal string Text { get; }
        internal UpdateKind Kind { get; }

        internal CommandManifestEntry(
            string command,
            string? description,
            string? language,
            int order,
            string? scopeName,
            bool hidden,
            bool ephemeral,
            string handlerName,
            string text,
            UpdateKind kind)
        {
            Command = command;
            Description = description;
            Language = language;
            Order = order;
            ScopeName = scopeName;
            Hidden = hidden;
            Ephemeral = ephemeral;
            HandlerName = handlerName;
            Text = text;
            Kind = kind;
        }
    }
}
