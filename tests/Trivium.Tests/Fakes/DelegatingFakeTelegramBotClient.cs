using System.Net;
using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Trivium.Testing.Fakes;

namespace Trivium.Tests.Fakes;

/// <summary>Delegates the members a specialized test client does not override to a <see cref="FakeTelegramBotClient"/>.</summary>
internal abstract class DelegatingFakeTelegramBotClient(long botId) : ITelegramBotClient
{
    private readonly FakeTelegramBotClient _inner = new(botId);
    private AsyncEventHandler<ApiResponseEventArgs>? _responseReceived;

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

    public event AsyncEventHandler<ApiRequestEventArgs>? OnMakingApiRequest
    {
        add { }
        remove { }
    }

    public event AsyncEventHandler<ApiResponseEventArgs>? OnApiResponseReceived
    {
        add => _responseReceived += value;
        remove => _responseReceived -= value;
    }

    public virtual Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
    {
        return _inner.SendRequest(request, ct);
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

    protected async ValueTask RaiseResponseAsync(GetUpdatesRequest request, CancellationToken ct)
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
}
