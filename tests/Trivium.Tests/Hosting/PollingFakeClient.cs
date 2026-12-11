using System.Threading.Channels;
using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Trivium.Testing;

namespace Trivium.Tests.Hosting;

/// <summary>
/// A polling client that feeds queued <c>GetUpdates</c> batches and blocks when the queue is empty, so tests control
/// exactly when the receive loop advances.
/// </summary>
internal sealed class PollingFakeClient : ITelegramBotClient
{
    private readonly FakeTelegramBotClient _inner;
    private readonly Channel<Update[]> _batches = Channel.CreateUnbounded<Update[]>();

    internal PollingFakeClient(long botId)
    {
        _inner = new FakeTelegramBotClient(botId);
    }

    internal GetUpdatesRequest? LastGetUpdates { get; private set; }

    internal void Enqueue(params Update[] updates)
    {
        if (!_batches.Writer.TryWrite(updates))
        {
            throw new InvalidOperationException("The polling fake client is closed.");
        }
    }

    public long BotId => _inner.BotId;

    public bool LocalBotServer => _inner.LocalBotServer;

    public TimeSpan Timeout
    {
        get => _inner.Timeout;
        set => _inner.Timeout = value;
    }

    public IExceptionParser ExceptionsParser
    {
        get => _inner.ExceptionsParser;
        set => _inner.ExceptionsParser = value;
    }

    event AsyncEventHandler<ApiRequestEventArgs>? ITelegramBotClient.OnMakingApiRequest
    {
        add { }
        remove { }
    }

    event AsyncEventHandler<ApiResponseEventArgs>? ITelegramBotClient.OnApiResponseReceived
    {
        add { }
        remove { }
    }

    public async Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
    {
        if (request is not GetUpdatesRequest getUpdates)
        {
            return default!;
        }

        LastGetUpdates = getUpdates;

        var updates = await _batches.Reader.ReadAsync(ct);

        return (T)(object)updates;
    }

    public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
    {
        return _inner.DownloadFile(filePath, destination, ct);
    }

    public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
    {
        return _inner.DownloadFile(file, destination, ct);
    }

    public Task<bool> TestApi(CancellationToken ct)
    {
        return _inner.TestApi(ct);
    }
}
