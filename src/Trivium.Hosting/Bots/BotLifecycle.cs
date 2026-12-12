using Microsoft.Extensions.DependencyInjection;
using Trivium.Exceptions;
using Trivium.Hosting.Polling;

namespace Trivium.Hosting.Bots;

/// <summary>
/// The default <see cref="IBotLifecycle"/>: it resolves each bot's keyed polling service on demand and delegates the
/// start, stop and restart to it. The polling service is a singleton, so the host's hosted service and this contract
/// control the same instance.
/// </summary>
internal sealed class BotLifecycle : IBotLifecycle
{
    private readonly IServiceProvider _provider;
    private readonly HashSet<string> _botNames;

    internal BotLifecycle(IServiceProvider provider, IEnumerable<string> botNames)
    {
        _provider = provider;
        _botNames = new HashSet<string>(botNames, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public bool IsRunning(string botName)
    {
        var polling = Resolve(botName);

        return polling.IsRunning;
    }

    /// <inheritdoc />
    public ValueTask StartAsync(string botName, CancellationToken ct)
    {
        var polling = Resolve(botName);

        return new ValueTask(polling.StartAsync(ct));
    }

    /// <inheritdoc />
    public ValueTask StopAsync(string botName, CancellationToken ct)
    {
        var polling = Resolve(botName);

        return new ValueTask(polling.StopAsync(ct));
    }

    /// <inheritdoc />
    public async ValueTask RestartAsync(string botName, CancellationToken ct)
    {
        var polling = Resolve(botName);

        await polling.StopAsync(ct);
        await polling.StartAsync(ct);
    }

    private BotPollingService Resolve(string botName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(botName);

        if (!_botNames.Contains(botName))
        {
            throw new TriviumConfigurationException(
                $"Bot '{botName}' is not registered with a managed polling transport.");
        }

        return _provider.GetRequiredKeyedService<BotPollingService>(botName);
    }
}
