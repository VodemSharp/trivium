using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Identifiers;

namespace Trivium.Testing;

/// <summary>
/// Dispatches updates in process through the real pipeline, with a recording fake client, a real service provider and a
/// controllable clock.
/// </summary>
public sealed class TriviumTestHost : IAsyncDisposable
{
    private readonly ServiceProvider _provider;
    private readonly TriviumDispatcher _dispatcher;

    internal TriviumTestHost(
        ServiceProvider provider,
        TriviumDispatcher dispatcher,
        FakeTelegramBotClient client,
        BotId botId)
    {
        _provider = provider;
        _dispatcher = dispatcher;
        Client = client;
        BotId = botId;
    }

    /// <summary>Gets the fake client that records the requests the handlers send.</summary>
    public FakeTelegramBotClient Client { get; }

    /// <summary>Gets the identifier the fake bot is registered under.</summary>
    public BotId BotId { get; }

    /// <summary>Gets the root provider the host creates a scope from for each dispatched update.</summary>
    public IServiceProvider Services => _provider;

    /// <summary>Dispatches one update through ingress, matching, guards, middleware and the handler.</summary>
    /// <param name="update">The update to dispatch.</param>
    /// <param name="ct">The cancellation token for the dispatch.</param>
    /// <returns>A task that completes when the dispatch finishes.</returns>
    public ValueTask DispatchAsync(Update update, CancellationToken ct = default)
    {
        return _dispatcher.DispatchAsync(BotId, update, ct);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _provider.DisposeAsync();
    }
}
