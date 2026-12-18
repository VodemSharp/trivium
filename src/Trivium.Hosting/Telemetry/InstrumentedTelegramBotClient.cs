using System.Diagnostics;
using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Trivium.Telemetry;

namespace Trivium.Hosting.Telemetry;

/// <summary>
/// Decorates an <see cref="ITelegramBotClient"/> with one activity and a duration/status metric per Bot API request.
/// Only the request method name and status are tagged; tokens, payloads and message content are never recorded.
/// </summary>
internal sealed class InstrumentedTelegramBotClient : ITelegramBotClient
{
    private const string DownloadFileMethodName = "downloadFile";
    private const string TestApiMethodName = "testApi";

    private readonly ITelegramBotClient _inner;
    private readonly long _botId;
    private readonly string _botName;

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

    internal InstrumentedTelegramBotClient(ITelegramBotClient inner, long botId, string botName)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentException.ThrowIfNullOrWhiteSpace(botName);

        _inner = inner;
        _botId = botId;
        _botName = botName;
    }

    public Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ObserveAsync(request.MethodName, () => _inner.SendRequest(request, ct));
    }

    public Task<bool> TestApi(CancellationToken ct)
    {
        return ObserveAsync(TestApiMethodName, () => _inner.TestApi(ct));
    }

    public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
    {
        return ObserveAsync(DownloadFileMethodName, () => _inner.DownloadFile(filePath, destination, ct));
    }

    public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
    {
        return ObserveAsync(DownloadFileMethodName, () => _inner.DownloadFile(file, destination, ct));
    }

    private async Task<T> ObserveAsync<T>(string methodName, Func<Task<T>> action)
    {
        using var activity = TriviumTelemetry.StartClientRequestActivity(_botId, _botName, methodName);
        var started = Stopwatch.GetTimestamp();
        var status = ClientRequestStatus.Ok;

        try
        {
            return await action();
        }
        catch (OperationCanceledException)
        {
            status = ClientRequestStatus.Cancelled;

            throw;
        }
        catch (ApiRequestException exception)
        {
            status = ClientRequestStatus.FromApiError(exception.ErrorCode);

            throw;
        }
        catch (Exception)
        {
            status = ClientRequestStatus.Error;

            throw;
        }
        finally
        {
            TriviumTelemetry.RecordClientRequest(
                activity,
                _botId,
                _botName,
                methodName,
                status,
                Stopwatch.GetElapsedTime(started));
        }
    }

    private async Task ObserveAsync(string methodName, Func<Task> action)
    {
        using var activity = TriviumTelemetry.StartClientRequestActivity(_botId, _botName, methodName);
        var started = Stopwatch.GetTimestamp();
        var status = ClientRequestStatus.Ok;

        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            status = ClientRequestStatus.Cancelled;

            throw;
        }
        catch (ApiRequestException exception)
        {
            status = ClientRequestStatus.FromApiError(exception.ErrorCode);

            throw;
        }
        catch (Exception)
        {
            status = ClientRequestStatus.Error;

            throw;
        }
        finally
        {
            TriviumTelemetry.RecordClientRequest(
                activity,
                _botId,
                _botName,
                methodName,
                status,
                Stopwatch.GetElapsedTime(started));
        }
    }
}
