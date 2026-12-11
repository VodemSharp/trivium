using System.Diagnostics.CodeAnalysis;
using Trivium.Identifiers;

namespace Trivium.Hosting.Bots;

/// <summary>
/// The immutable set of bots the application was built with. It is populated once at registration and never changes;
/// adding or removing a bot requires a restart.
/// </summary>
public interface IBotRegistry
{
    /// <summary>Gets every configured bot in declaration order.</summary>
    IReadOnlyList<BotDescriptor> Bots { get; }

    /// <summary>Tries to find a bot by its configuration name.</summary>
    /// <param name="name">The bot name.</param>
    /// <param name="descriptor">
    /// The matching descriptor when the method returns <see langword="true"/>; otherwise <see langword="null"/>.
    /// </param>
    /// <returns><see langword="true"/> when a bot uses that name; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is <see langword="null"/>.</exception>
    bool TryFindByName(string name, [NotNullWhen(true)] out BotDescriptor? descriptor);

    /// <summary>Tries to find a bot by the numeric identifier in its token.</summary>
    /// <param name="botId">The bot identifier.</param>
    /// <param name="descriptor">
    /// The matching descriptor when the method returns <see langword="true"/>; otherwise <see langword="null"/>.
    /// </param>
    /// <returns><see langword="true"/> when a bot uses that identifier; otherwise <see langword="false"/>.</returns>
    bool TryFindById(BotId botId, [NotNullWhen(true)] out BotDescriptor? descriptor);
}
