using Trivium.Identifiers;

namespace Trivium.Bots;

/// <summary>The identity of the bot handling one update.</summary>
public sealed class BotInfo
{
    /// <summary>Initializes the identity.</summary>
    /// <param name="name">The configured bot name, or <see langword="null"/> when the dispatcher has none.</param>
    /// <param name="id">The numeric bot identifier.</param>
    /// <param name="username">
    /// The canonical username without the leading <c>@</c>, or <see langword="null"/> when it is unknown.
    /// </param>
    /// <param name="usernameAliases">
    /// Additional usernames accepted for <c>/command@username</c> normalization, such as the previous username during a
    /// rename.
    /// </param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="usernameAliases"/> is <see langword="null"/>.</exception>
    public BotInfo(string? name, BotId id, string? username, IReadOnlyList<string> usernameAliases)
    {
        ArgumentNullException.ThrowIfNull(usernameAliases);

        Name = name;
        Id = id;
        Username = username;
        UsernameAliases = [.. usernameAliases];
    }

    /// <summary>Gets the configured bot name, or <see langword="null"/> when the dispatcher has none.</summary>
    public string? Name { get; }

    /// <summary>Gets the numeric bot identifier.</summary>
    public BotId Id { get; }

    /// <summary>Gets the canonical username without the leading <c>@</c>, or <see langword="null"/> when it is unknown.</summary>
    public string? Username { get; }

    /// <summary>Gets the additional usernames accepted for <c>/command@username</c> normalization.</summary>
    public IReadOnlyList<string> UsernameAliases { get; }
}
