using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Trivium.Exceptions;
using Trivium.Identifiers;
using TriviumChatId = Trivium.Identifiers.ChatId;

namespace Trivium.Hosting.RateLimiting;

/// <summary>
/// Decorates an <see cref="ITelegramBotClient"/> with the registered <see cref="IOutboundRateLimiter"/>. A rejected
/// request throws <see cref="TriviumRateLimitException"/> before reaching the inner client.
/// </summary>
internal sealed class RateLimitedTelegramBotClient : ITelegramBotClient
{
    private readonly ITelegramBotClient _inner;
    private readonly IOutboundRateLimiter _limiter;
    private readonly BotId _botId;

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
        add => _inner.OnMakingApiRequest += value;
        remove => _inner.OnMakingApiRequest -= value;
    }

    public event AsyncEventHandler<ApiResponseEventArgs>? OnApiResponseReceived
    {
        add => _inner.OnApiResponseReceived += value;
        remove => _inner.OnApiResponseReceived -= value;
    }

    internal RateLimitedTelegramBotClient(ITelegramBotClient inner, IOutboundRateLimiter limiter, BotId botId)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(limiter);

        _inner = inner;
        _limiter = limiter;
        _botId = botId;
    }

    public Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        return AcquireAndRunAsync(CreateRequest(request), () => _inner.SendRequest(request, ct), ct);
    }

    public Task<bool> TestApi(CancellationToken ct)
    {
        var request = new OutboundRequest(_botId, "testApi");

        return AcquireAndRunAsync(request, () => _inner.TestApi(ct), ct);
    }

    public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
    {
        var request = new OutboundRequest(_botId, "downloadFile");

        return AcquireAndRunAsync(request, () => _inner.DownloadFile(filePath, destination, ct), ct);
    }

    public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
    {
        var request = new OutboundRequest(_botId, "downloadFile");

        return AcquireAndRunAsync(request, () => _inner.DownloadFile(file, destination, ct), ct);
    }

    private OutboundRequest CreateRequest(IRequest request)
    {
        if (request is not IChatTargetable targetable)
        {
            return new OutboundRequest(_botId, request.MethodName);
        }

        var targetChat = targetable.ChatId;

        if (targetChat?.Identifier is { } identifier && identifier != 0)
        {
            return new OutboundRequest(_botId, request.MethodName, new TriviumChatId(identifier));
        }

        return new OutboundRequest(_botId, request.MethodName, chatUsername: targetChat?.Username);
    }

    private async Task<T> AcquireAndRunAsync<T>(OutboundRequest request, Func<Task<T>> action, CancellationToken ct)
    {
        var result = await _limiter.AcquireAsync(request, ct);

        if (result is OutboundRateLimitResult.Rejected)
        {
            throw CreateRateLimitException();
        }

        return await action();
    }

    private async Task AcquireAndRunAsync(OutboundRequest request, Func<Task> action, CancellationToken ct)
    {
        var result = await _limiter.AcquireAsync(request, ct);

        if (result is OutboundRateLimitResult.Rejected)
        {
            throw CreateRateLimitException();
        }

        await action();
    }

    private static TriviumRateLimitException CreateRateLimitException()
    {
        return new TriviumRateLimitException(
            "The outbound rate limiter rejected the Telegram request because its wait queue is full.");
    }
}
