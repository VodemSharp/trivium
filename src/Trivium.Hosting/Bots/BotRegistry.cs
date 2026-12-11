using System.Diagnostics.CodeAnalysis;
using Trivium.Identifiers;

namespace Trivium.Hosting.Bots;

/// <summary>The immutable lookup built once from the validated bot options.</summary>
internal sealed class BotRegistry : IBotRegistry
{
    private readonly Dictionary<string, BotDescriptor> _byName;
    private readonly Dictionary<BotId, BotDescriptor> _byId;

    internal BotRegistry(IReadOnlyList<BotDescriptor> bots)
    {
        Bots = [.. bots];

        var byName = new Dictionary<string, BotDescriptor>(Bots.Count, StringComparer.Ordinal);
        var byId = new Dictionary<BotId, BotDescriptor>(Bots.Count);

        foreach (var bot in Bots)
        {
            byName.Add(bot.Name, bot);

            if (bot.BotId is { } botId)
            {
                byId.Add(botId, bot);
            }
        }

        _byName = byName;
        _byId = byId;
    }

    public IReadOnlyList<BotDescriptor> Bots { get; }

    public bool TryFindByName(string name, [NotNullWhen(true)] out BotDescriptor? descriptor)
    {
        ArgumentNullException.ThrowIfNull(name);

        return _byName.TryGetValue(name, out descriptor);
    }

    public bool TryFindById(BotId botId, [NotNullWhen(true)] out BotDescriptor? descriptor)
    {
        return _byId.TryGetValue(botId, out descriptor);
    }
}
