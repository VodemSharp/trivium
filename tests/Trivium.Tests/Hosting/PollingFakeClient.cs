using System.Net;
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
    private readonly List<int?> _offsets = [];
    private AsyncEventHandler<ApiResponseEventArgs>? _responseReceived;
    private Exception? _nextFailure;
    private int _fatal;
    private int _getUpdatesCount;

    internal PollingFakeClient(long botId)
    {
        _inner = new FakeTelegramBotClient(botId);
    }

    internal GetUpdatesRequest? LastGetUpdates { get; private set; }

    /// <summary>Gets the number of <c>GetUpdates</c> requests the receiver has made so far.</summary>
    internal int GetUpdatesCount => Volatile.Read(ref _getUpdatesCount);

    /// <summary>Gets the offset sent on each <c>GetUpdates</c> request, in order.</summary>
    internal IReadOnlyList<int?> GetUpdatesOffsets => _offsets;

    internal void Enqueue(params Update[] updates)
    {
        if (!_batches.Writer.TryWrite(updates))
        {
            throw new InvalidOperationException("The polling fake client is closed.");
        }
    }

    internal void FailNext(Exception exception)
    {
        Interlocked.Exchange(ref _nextFailure, exception);
    }

    /// <summary>Makes the next poll return no batch, which the receiver treats as a fatal error.</summary>
    internal void FailFatal()
    {
        Interlocked.Exchange(ref _fatal, 1);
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
        add => _responseReceived += value;
        remove => _responseReceived -= value;
    }

    public async Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
    {
        if (request is not GetUpdatesRequest getUpdates)
        {
            var unsupported = CreateNullResponse<T>();

            return await unsupported;
        }

        LastGetUpdates = getUpdates;
        _offsets.Add(getUpdates.Offset);
        Interlocked.Increment(ref _getUpdatesCount);

        if (Interlocked.Exchange(ref _nextFailure, null) is { } failure)
        {
            throw failure;
        }

        if (Interlocked.Exchange(ref _fatal, 0) == 1)
        {
            var fatal = CreateNullResponse<T>();

            return await fatal;
        }

        var updates = await _batches.Reader.ReadAsync(ct);

        await RaiseResponseAsync(getUpdates, ct);

        return (T)(object)updates;
    }

    private static Task<T> CreateNullResponse<T>()
    {
        object response = Task.FromResult<T?>(default);

        return (Task<T>)response;
    }

    private async ValueTask RaiseResponseAsync(GetUpdatesRequest request, CancellationToken ct)
    {
        var handler = _responseReceived;

        if (handler is null)
        {
            return;
        }

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "https://example.test");
        using var response = new HttpResponseMessage(HttpStatusCode.OK);
        var requestArgs = new ApiRequestEventArgs(request, httpRequest);
        var args = new ApiResponseEventArgs(response, requestArgs);

        await handler(this, args, ct);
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
