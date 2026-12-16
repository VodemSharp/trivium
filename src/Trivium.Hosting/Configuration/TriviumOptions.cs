namespace Trivium.Hosting.Configuration;

/// <summary>The validated application configuration produced by <see cref="TriviumBuilder"/>.</summary>
public sealed class TriviumOptions
{
    /// <summary>Gets the configured bots in declaration order.</summary>
    public IReadOnlyList<BotOptions> Bots { get; }

    internal TriviumOptions(IReadOnlyList<BotOptions> bots)
    {
        Bots = bots;
    }
}
