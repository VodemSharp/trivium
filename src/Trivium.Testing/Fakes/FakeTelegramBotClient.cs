using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;

namespace Trivium.Testing.Fakes;

/// <summary>
/// An <see cref="ITelegramBotClient"/> that records requests and returns queued responses.
/// </summary>
public sealed class FakeTelegramBotClient : ITelegramBotClient
{
    private readonly List<IRequest> _requests = [];
    private readonly Dictionary<Type, object> _responses = [];

    /// <inheritdoc />
    public long BotId { get; }

    /// <inheritdoc />
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <inheritdoc />
    public IExceptionParser ExceptionsParser { get; set; } = new DefaultExceptionParser();

    /// <inheritdoc />
    public bool LocalBotServer { get; }

    // The fake records requests directly and never raises the transport events.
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

    /// <summary>Gets the requests sent through <see cref="SendRequest{T}"/>, in order.</summary>
    public IReadOnlyList<IRequest> Requests => _requests;

    /// <summary>
    /// Initializes a new instance of the <see cref="FakeTelegramBotClient"/> class.
    /// </summary>
    /// <param name="botId">The numeric bot identifier reported by the fake.</param>
    /// <param name="localBotServer">Whether the fake reports a local Bot API server.</param>
    public FakeTelegramBotClient(long botId = 1, bool localBotServer = false)
    {
        BotId = botId;
        LocalBotServer = localBotServer;
    }

    /// <summary>Queues the response returned for the next request of <typeparamref name="TResponse"/>.</summary>
    /// <typeparam name="TResponse">The response type.</typeparam>
    /// <param name="response">The response to return.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="response"/> is <see langword="null"/>.</exception>
    public void Enqueue<TResponse>(TResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        _responses[typeof(TResponse)] = response;
    }

    /// <inheritdoc />
    /// <exception cref="InvalidOperationException">
    /// Thrown when no response of type <typeparamref name="T"/> is queued for the request.
    /// </exception>
    public Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        _requests.Add(request);

        if (_responses.TryGetValue(typeof(T), out var queued) && queued is T typed)
        {
            return Task.FromResult(typed);
        }

        throw new InvalidOperationException($"No response of type {typeof(T).Name} is queued for the request.");
    }

    /// <inheritdoc />
    public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(destination);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(destination);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<bool> TestApi(CancellationToken ct)
    {
        return Task.FromResult(true);
    }
}
