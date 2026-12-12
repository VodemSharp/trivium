using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Requests;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Trivium.Dispatch;
using Trivium.Hosting.Health;
using Trivium.Identifiers;

namespace Trivium.Hosting.Polling;

/// <summary>
/// Receives updates for one bot with long polling and dispatches them through the bot's keyed dispatcher. The dispatcher
/// is resolved when the loop starts, after <see cref="Bots.BotIdentityService"/> has resolved usernames and materialized
/// the dispatchers, and polling errors are retried forever with a capped backoff until host shutdown. A fatal receiver
/// error stops the loop, reports the bot as stopped and requests host shutdown through
/// <see cref="IHostApplicationLifetime"/>.
/// </summary>
internal sealed partial class BotPollingService : BackgroundService
{
    private readonly BotId _botId;
    private readonly ITelegramBotClient _client;
    private readonly IServiceProvider _provider;
    private readonly IReadOnlyList<UpdateType> _allowedUpdates;
    private readonly BotHealthTracker _health;
    private readonly TimeSpan _shutdownTimeout;
    private readonly IHostApplicationLifetime? _lifetime;
    private readonly SemaphoreSlim _handlerGate = new(1, 1);
    private readonly CancellationTokenSource _handlerCts = new();
    private readonly ILogger<BotPollingService> _logger;
    private readonly TimeProvider _timeProvider;
    private int _consecutiveFailures;
    private DateTimeOffset _lastErrorAt = DateTimeOffset.MinValue;
    private bool _draining;

    /// <summary>Gets the bot name this loop serves.</summary>
    internal string BotName { get; }

    internal BotPollingService(
        string botName,
        BotId botId,
        ITelegramBotClient client,
        IServiceProvider provider,
        IReadOnlyList<UpdateType> allowedUpdates,
        BotHealthTracker health,
        TimeSpan shutdownTimeout,
        IHostApplicationLifetime? lifetime,
        ILogger<BotPollingService> logger,
        TimeProvider timeProvider)
    {
        _botId = botId;
        _client = client;
        _provider = provider;
        _allowedUpdates = allowedUpdates;
        _health = health;
        _shutdownTimeout = shutdownTimeout;
        _lifetime = lifetime;
        _logger = logger;
        _timeProvider = timeProvider;
        BotName = botName;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var dispatcher = _provider.GetRequiredKeyedService<IUpdateDispatcher>(BotName);
        var options = new ReceiverOptions
        {
            AllowedUpdates = [.. _allowedUpdates]
        };

        LogStarted(_logger, BotName);
        _health.Started(BotName);

        AsyncEventHandler<ApiResponseEventArgs> responseHandler = (_, args, _) =>
        {
            var request = args.ApiRequestEventArgs.Request;

            if (request is GetUpdatesRequest && args.ResponseMessage.IsSuccessStatusCode)
            {
                _health.Succeeded(BotName, _timeProvider.GetUtcNow());
            }

            return ValueTask.CompletedTask;
        };

        try
        {
            _client.OnApiResponseReceived += responseHandler;

            _client.StartReceiving(
                async (_, update, _) =>
                {
                    await HandleUpdateAsync(dispatcher, update, _handlerCts.Token);
                },
                async (_, exception, source, ct) =>
                {
                    await HandleErrorAsync(exception, source, ct);
                },
                options,
                stoppingToken);

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            await DrainAsync();
        }
        finally
        {
            _client.OnApiResponseReceived -= responseHandler;
            _health.Stopped(BotName);
            LogStopped(_logger, BotName);
        }
    }

    /// <summary>Dispatches one received update and resets the retry counter.</summary>
    /// <param name="dispatcher">The bot's dispatcher.</param>
    /// <param name="update">The received update.</param>
    /// <param name="ct">The handler cancellation token.</param>
    /// <returns>A task that completes when the update is handled.</returns>
    private async Task HandleUpdateAsync(IUpdateDispatcher dispatcher, Update update, CancellationToken ct)
    {
        if (Volatile.Read(ref _draining))
        {
            return;
        }

        await _handlerGate.WaitAsync(ct);

        try
        {
            if (Volatile.Read(ref _draining))
            {
                return;
            }

            await dispatcher.DispatchAsync(_botId, update, ct);
            _consecutiveFailures = 0;
        }
        finally
        {
            _handlerGate.Release();
        }
    }

    /// <summary>Waits for the in-flight update, then cancels it when the shutdown budget expires.</summary>
    private async Task DrainAsync()
    {
        Volatile.Write(ref _draining, true);

        var drained = await _handlerGate.WaitAsync(_shutdownTimeout, CancellationToken.None);

        if (drained)
        {
            _handlerGate.Release();
            return;
        }

        LogDrainTimeout(_logger, BotName, _shutdownTimeout);
        await _handlerCts.CancelAsync();

        var released = await _handlerGate.WaitAsync(_shutdownTimeout, CancellationToken.None);

        if (!released)
        {
            LogDrainAbandoned(_logger, BotName);
            return;
        }

        _handlerGate.Release();
    }

    /// <summary>Handles a polling, update-handler or fatal error from the receiving loop.</summary>
    /// <param name="exception">The error.</param>
    /// <param name="source">Where the error came from.</param>
    /// <param name="ct">The receiver's cancellation token.</param>
    /// <returns>A task that completes after the retry delay.</returns>
    private async Task HandleErrorAsync(Exception exception, HandleErrorSource source, CancellationToken ct)
    {
        if (ct.IsCancellationRequested)
        {
            return;
        }

        switch (source)
        {
            case HandleErrorSource.HandleUpdateError:
            {
                LogUpdateFailed(_logger, BotName, exception);
                return;
            }
            case HandleErrorSource.FatalError:
            {
                _health.Failed(BotName, _timeProvider.GetUtcNow(), DescribeFailure(exception));
                _health.Stopped(BotName);
                LogFatal(_logger, BotName, exception);
                _lifetime?.StopApplication();
                return;
            }
            case HandleErrorSource.PollingError:
            {
                var now = _timeProvider.GetUtcNow();

                if (now - _lastErrorAt > PollingRetryPolicy.MaxDelay)
                {
                    _consecutiveFailures = 0;
                }

                _lastErrorAt = now;
                _consecutiveFailures++;
                _health.Failed(BotName, now, DescribeFailure(exception));

                var delay = PollingRetryPolicy.GetDelay(_consecutiveFailures, exception, Random.Shared.NextDouble());

                switch (exception)
                {
                    case ApiRequestException { ErrorCode: 401 or 409 } api:
                    {
                        LogPollingFailure(_logger, BotName, api.ErrorCode, delay, exception);
                        break;
                    }
                    case ApiRequestException { ErrorCode: 429 }:
                    {
                        LogRateLimited(_logger, BotName, delay, exception);
                        break;
                    }
                    default:
                    {
                        LogRetrying(_logger, BotName, delay, exception);
                        break;
                    }
                }

                await Task.Delay(delay, _timeProvider, ct);
                return;
            }
            default:
                return;
        }
    }

    /// <summary>Returns a safe failure description that never includes a token or a raw transport message.</summary>
    private static string DescribeFailure(Exception exception)
    {
        if (exception is ApiRequestException api)
        {
            return $"ApiRequestException {api.ErrorCode}";
        }

        var type = exception.GetType();

        return type.Name;
    }

    /// <inheritdoc />
    public override void Dispose()
    {
        _handlerCts.Dispose();
        _handlerGate.Dispose();
        base.Dispose();
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "PollingStarted",
        Level = LogLevel.Information,
        Message = "Polling started for bot {BotName}.")]
    private static partial void LogStarted(ILogger logger, string botName);

    [LoggerMessage(
        EventId = 2,
        EventName = "PollingStopped",
        Level = LogLevel.Information,
        Message = "Polling stopped for bot {BotName}.")]
    private static partial void LogStopped(ILogger logger, string botName);

    [LoggerMessage(
        EventId = 3,
        EventName = "PollingUpdateFailed",
        Level = LogLevel.Error,
        Message = "Update handling failed for bot {BotName}; polling continues.")]
    private static partial void LogUpdateFailed(ILogger logger, string botName, Exception exception);

    [LoggerMessage(
        EventId = 4,
        EventName = "PollingRetry",
        Level = LogLevel.Warning,
        Message = "Polling failed for bot {BotName}; retrying in {Delay}.")]
    private static partial void LogRetrying(ILogger logger, string botName, TimeSpan delay, Exception exception);

    [LoggerMessage(
        EventId = 5,
        EventName = "PollingRateLimited",
        Level = LogLevel.Warning,
        Message = "Polling for bot {BotName} was rate limited; retrying in {Delay}.")]
    private static partial void LogRateLimited(ILogger logger, string botName, TimeSpan delay, Exception exception);

    [LoggerMessage(
        EventId = 6,
        EventName = "PollingUnauthorizedOrConflict",
        Level = LogLevel.Error,
        Message = "Polling for bot {BotName} failed with status {ErrorCode}; retrying in {Delay}. A 401 means the token is invalid and needs a restart; a 409 means another poller is using this bot.")]
    private static partial void LogPollingFailure(
        ILogger logger,
        string botName,
        int errorCode,
        TimeSpan delay,
        Exception exception);

    [LoggerMessage(
        EventId = 7,
        EventName = "PollingFatal",
        Level = LogLevel.Critical,
        Message = "Polling stopped for bot {BotName} after a fatal error.")]
    private static partial void LogFatal(ILogger logger, string botName, Exception exception);

    [LoggerMessage(
        EventId = 8,
        EventName = "PollingDrainTimeout",
        Level = LogLevel.Warning,
        Message = "Polling for bot {BotName} did not drain within {Timeout}; canceling the in-flight update.")]
    private static partial void LogDrainTimeout(ILogger logger, string botName, TimeSpan timeout);

    [LoggerMessage(
        EventId = 9,
        EventName = "PollingDrainAbandoned",
        Level = LogLevel.Warning,
        Message = "Polling for bot {BotName} still had an in-flight update after cancellation.")]
    private static partial void LogDrainAbandoned(ILogger logger, string botName);
}
