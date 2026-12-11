using Trivium.Exceptions;

namespace Trivium.Hosting.Configuration;

/// <summary>Configures the bots and application options passed to <c>AddTrivium</c>.</summary>
public sealed class TriviumBuilder
{
    private readonly List<BotDefinition> _bots = [];

    /// <summary>Adds one bot.</summary>
    /// <param name="name">The bot name routes are scoped with.</param>
    /// <param name="configure">Configures the bot's transport.</param>
    /// <returns>This builder.</returns>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="name"/> is empty or already configured.
    /// </exception>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    public TriviumBuilder AddBot(string name, Action<BotBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A bot name must not be empty.", nameof(name));
        }

        if (_bots.Any(bot => string.Equals(bot.Name, name, StringComparison.Ordinal)))
        {
            throw new ArgumentException($"A bot named '{name}' is already configured.", nameof(name));
        }

        var builder = new BotBuilder();

        configure(builder);

        _bots.Add(new BotDefinition(name, builder.Transport));

        return this;
    }

    internal TriviumOptions Build()
    {
        if (_bots.Count == 0)
        {
            throw new TriviumConfigurationException("At least one bot must be configured.");
        }

        var bots = new BotOptions[_bots.Count];

        for (var index = 0; index < _bots.Count; index++)
        {
            var definition = _bots[index];

            if (definition.Transport is not { } transport)
            {
                throw new TriviumConfigurationException(
                    $"Bot '{definition.Name}' has no transport configured; " +
                    "call UsePolling(), UseWebhook() or UseNone().");
            }

            bots[index] = new BotOptions(definition.Name, transport);
        }

        return new TriviumOptions(bots);
    }

    private sealed class BotDefinition
    {
        internal BotDefinition(string name, BotTransport? transport)
        {
            Name = name;
            Transport = transport;
        }

        internal string Name { get; }

        internal BotTransport? Transport { get; }
    }
}
