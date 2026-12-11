using Trivium.Identifiers;

namespace Trivium.Hosting.Configuration;

/// <summary>The validated configuration of one bot.</summary>
public sealed class BotOptions
{
    internal BotOptions(string name, BotTransport transport, BotId? botId, string? token)
    {
        Name = name;
        Transport = transport;
        BotId = botId;
        Token = token;
    }

    /// <summary>Gets the bot name routes are scoped with.</summary>
    public string Name { get; }

    /// <summary>Gets the transport the bot uses.</summary>
    public BotTransport Transport { get; }

    /// <summary>
    /// Gets the numeric bot identifier derived from the token prefix, or <see langword="null"/> when the bot has no
    /// token (a disabled bot that only reserves a name).
    /// </summary>
    public BotId? BotId { get; }

    /// <summary>Gets the token the Telegram client is created from, when one was configured.</summary>
    internal string? Token { get; }
}
