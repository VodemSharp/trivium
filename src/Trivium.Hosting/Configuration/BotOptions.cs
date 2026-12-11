namespace Trivium.Hosting.Configuration;

/// <summary>The validated configuration of one bot.</summary>
public sealed class BotOptions
{
    internal BotOptions(string name, BotTransport transport)
    {
        Name = name;
        Transport = transport;
    }

    /// <summary>Gets the bot name routes are scoped with.</summary>
    public string Name { get; }

    /// <summary>Gets the transport the bot uses.</summary>
    public BotTransport Transport { get; }
}
