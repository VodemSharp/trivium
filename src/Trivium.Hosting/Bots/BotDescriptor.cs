using Trivium.Hosting.Configuration;
using Trivium.Identifiers;

namespace Trivium.Hosting.Bots;

/// <summary>The runtime identity of one configured bot.</summary>
public sealed class BotDescriptor
{
    internal BotDescriptor(BotOptions options)
    {
        Name = options.Name;
        BotId = options.BotId;
        Transport = options.Transport;
        Username = options.Username;
        UsernameAliases = options.UsernameAliases;
    }

    /// <summary>Gets the bot name routes are scoped with.</summary>
    public string Name { get; }

    /// <summary>
    /// Gets the numeric bot identifier derived from the token prefix, or <see langword="null"/> when the bot has no
    /// token.
    /// </summary>
    public BotId? BotId { get; }

    /// <summary>Gets the transport the bot uses.</summary>
    public BotTransport Transport { get; }

    /// <summary>Gets the canonical username, or <see langword="null"/> when none was configured.</summary>
    public string? Username { get; internal set; }

    /// <summary>Gets the additional usernames accepted for <c>/command@username</c> normalization.</summary>
    public IReadOnlyList<string> UsernameAliases { get; }
}
