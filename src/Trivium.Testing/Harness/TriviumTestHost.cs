using Microsoft.Extensions.DependencyInjection;
using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Testing.Fakes;

namespace Trivium.Testing.Harness;

/// <summary>
/// Dispatches updates in process through the real pipeline, with a recording fake client, a real service provider and a
/// controllable clock.
/// </summary>
public sealed class TriviumTestHost : IAsyncDisposable
{
    private readonly ServiceProvider _provider;
    private readonly TriviumDispatcher _dispatcher;
    private readonly BotId _botId;

    /// <summary>Gets the fake client that records the requests the handlers send.</summary>
    public FakeTelegramBotClient Client { get; }

    /// <summary>Gets the root provider the host creates a scope from for each dispatched update.</summary>
    public IServiceProvider Services => _provider;

    internal TriviumTestHost(
        ServiceProvider provider,
        TriviumDispatcher dispatcher,
        FakeTelegramBotClient client,
        BotId botId)
    {
        _provider = provider;
        _dispatcher = dispatcher;
        _botId = botId;
        Client = client;
    }

    /// <summary>Dispatches one update through ingress, matching, guards, middleware and the handler.</summary>
    /// <param name="update">The update to dispatch.</param>
    /// <param name="ct">The cancellation token for the dispatch.</param>
    /// <returns>The dispatch verdict.</returns>
    public ValueTask<DispatchResult> DispatchAsync(Update update, CancellationToken ct = default)
    {
        return _dispatcher.DispatchAsync(_botId, update, ct);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        return _provider.DisposeAsync();
    }
}
