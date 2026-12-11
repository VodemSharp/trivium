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
}
