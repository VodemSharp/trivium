using Telegram.Bot.Types;

namespace Trivium.Hosting.Configuration;

/// <summary>The command synchronization configuration of one bot.</summary>
public sealed class CommandSyncOptions
{
    /// <summary>Initializes a new instance of the <see cref="CommandSyncOptions"/> class.</summary>
    /// <param name="mode">How the generated catalog is synchronized.</param>
    /// <param name="scopes">The scopes to synchronize; when empty, the default scope is used.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="scopes"/> is <see langword="null"/>.</exception>
    public CommandSyncOptions(CommandSyncMode mode, params BotCommandScope[] scopes)
    {
        ArgumentNullException.ThrowIfNull(scopes);

        IReadOnlyList<BotCommandScope> configured = scopes.Length == 0 ? [BotCommandScope.Default()] : scopes;

        Mode = mode;
        Scopes = [.. configured];
    }

    /// <summary>Gets how the generated catalog is synchronized.</summary>
    public CommandSyncMode Mode { get; }

    /// <summary>Gets the scopes synchronized at startup.</summary>
    public IReadOnlyList<BotCommandScope> Scopes { get; }
}
