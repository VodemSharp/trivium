using System.Globalization;
using Telegram.Bot.Types.Enums;

namespace Trivium.Routing;

/// <summary>
/// One command declared in the generated command manifest: its command name, description, scope, language and
/// visibility flags. <c>BotCommandSyncService</c> groups entries by scope and language and resolves descriptions before
/// calling Telegram.
/// </summary>
public sealed class CommandManifestEntry
{
    /// <summary>Gets the command name without the leading slash.</summary>
    public string Command { get; }

    /// <summary>
    /// Gets the description or fallback text. It can be <see langword="null"/> only for a hidden entry, which is never
    /// advertised.
    /// </summary>
    public string? Description { get; }

    /// <summary>
    /// Gets the Telegram command scope type, or <see langword="null"/> when the entry joins every scope configured with
    /// <c>WithCommandSync</c>.
    /// </summary>
    public BotCommandScopeType? Scope { get; }

    /// <summary>
    /// Gets the two-letter ISO 639-1 language code of the entry, or <see langword="null"/> for the default language.
    /// </summary>
    public string? Language { get; }

    /// <summary>Gets a value indicating whether the entry is kept out of <c>SetMyCommands</c>.</summary>
    public bool Hidden { get; }

    /// <summary>Gets a value indicating whether the command sends an ephemeral message.</summary>
    public bool Ephemeral { get; }

    /// <summary>Initializes a command manifest entry.</summary>
    /// <param name="command">The command name without the leading slash.</param>
    /// <param name="description">
    /// The description or fallback text; required unless <paramref name="hidden"/> is <see langword="true"/>.
    /// </param>
    /// <param name="scope">
    /// The Telegram command scope type, or <see langword="null"/> to include the entry in every configured scope.
    /// </param>
    /// <param name="language">The two-letter ISO 639-1 language code, or <see langword="null"/> for the default.</param>
    /// <param name="hidden">Whether the entry is kept out of <c>SetMyCommands</c>.</param>
    /// <param name="ephemeral">Whether the command sends an ephemeral message.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="command"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="command"/> is not a valid Telegram command name, when <paramref name="description"/>
    /// is empty for a visible entry, or when <paramref name="language"/> is not a two-letter ISO 639-1 code.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="scope"/> is not a defined value.</exception>
    public CommandManifestEntry(
        string command,
        string? description,
        BotCommandScopeType? scope = null,
        string? language = null,
        bool hidden = false,
        bool ephemeral = false)
    {
        ValidateCommand(command);

        if (!hidden)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(description);
        }

        if (scope is { } scopeType && !Enum.IsDefined(scopeType))
        {
            throw new ArgumentOutOfRangeException(nameof(scope), scope, "The command scope is not defined.");
        }

        Command = command;
        Description = string.IsNullOrWhiteSpace(description) ? null : description;
        Scope = scope;
        Language = NormalizeLanguage(language);
        Hidden = hidden;
        Ephemeral = ephemeral;
    }

    private static void ValidateCommand(string command)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(command);

        if (command.Length > 32)
        {
            throw new ArgumentException("A command name must not be longer than 32 characters.", nameof(command));
        }

        for (var index = 0; index < command.Length; index++)
        {
            var character = command[index];

            if (character is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '_'))
            {
                throw new ArgumentException(
                    "A command name may contain only lowercase letters, digits and underscores.",
                    nameof(command));
            }
        }
    }

    private static string? NormalizeLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return null;
        }

        var normalized = language.Trim();

        if (normalized.Length is not 2 || !normalized.All(char.IsAsciiLetter))
        {
            throw new ArgumentException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"The language '{language}' is not a two-letter ISO 639-1 code."),
                nameof(language));
        }

        return normalized.ToLowerInvariant();
    }
}
