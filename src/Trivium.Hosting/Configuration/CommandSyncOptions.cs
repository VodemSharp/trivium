using System.Globalization;
using Telegram.Bot.Types;

namespace Trivium.Hosting.Configuration;

/// <summary>The command synchronization configuration of one bot.</summary>
public sealed class CommandSyncOptions
{
    /// <summary>Gets how the generated manifest is synchronized.</summary>
    public CommandSyncMode Mode { get; }

    /// <summary>Gets the scopes synchronized at startup.</summary>
    public IReadOnlyList<BotCommandScope> Scopes { get; }

    /// <summary>
    /// Gets the additional two-letter ISO 639-1 language codes synchronized besides the default language. Languages
    /// declared by <c>[CommandDescription]</c> attributes are synchronized automatically; this list covers languages
    /// resolved by an <c>ICommandDescriptionLocalizer</c> without a declared description entry.
    /// </summary>
    public IReadOnlyList<string> Languages { get; }

    /// <summary>Initializes a new instance of the <see cref="CommandSyncOptions"/> class.</summary>
    /// <param name="mode">How the generated manifest is synchronized.</param>
    /// <param name="scopes">The scopes to synchronize; when empty, the default scope is used.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="scopes"/> is <see langword="null"/>.</exception>
    public CommandSyncOptions(CommandSyncMode mode, params BotCommandScope[] scopes)
        : this(mode, scopes, [])
    {
    }

    private CommandSyncOptions(
        CommandSyncMode mode,
        IReadOnlyList<BotCommandScope> scopes,
        IReadOnlyList<string> languages)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        ArgumentNullException.ThrowIfNull(languages);

        var configuredScopes = scopes.Count == 0 ? [BotCommandScope.Default()] : scopes;

        Mode = mode;
        Scopes = [.. configuredScopes];
        Languages = NormalizeLanguages(languages);
    }

    internal CommandSyncOptions WithLanguages(IReadOnlyList<string> languages)
    {
        ArgumentNullException.ThrowIfNull(languages);

        return new CommandSyncOptions(Mode, Scopes, languages);
    }

    private static string[] NormalizeLanguages(IReadOnlyList<string> languages)
    {
        var normalized = new List<string>(languages.Count);
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var language in languages)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(language, nameof(languages));

            var code = language.Trim();

            if (code.Length is not 2 || !code.All(char.IsAsciiLetter))
            {
                throw new ArgumentException(
                    string.Create(
                        CultureInfo.InvariantCulture,
                        $"The command language '{language}' is not a two-letter ISO 639-1 code."),
                    nameof(languages));
            }

            var lower = code.ToLowerInvariant();

            if (seen.Add(lower))
            {
                normalized.Add(lower);
            }
        }

        return [.. normalized];
    }
}
