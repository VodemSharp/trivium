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
/// Receives updates for one bot with long polling and dispatches them through the bot's keyed dispatcher. The service is
/// restartable: <see cref="StartAsync"/> and <see cref="StopAsync"/> may be called repeatedly, so one bot can be stopped
/// or restarted without touching the others. The dispatcher is resolved when the loop starts, after
/// <see cref="Bots.BotIdentityService"/> has resolved usernames and materialized the dispatchers. Polling errors use a
/// capped exponential backoff; three consecutive 401, 403 or 409 failures open the circuit breaker and stop the loop. A
/// fatal receiver error also stops the loop, reports the bot as stopped and requests host shutdown through
/// <see cref="IHostApplicationLifetime"/>.
/// </summary>
internal sealed partial class BotPollingService : IHostedService, IDisposable, IAsyncDisposable
{
    private readonly BotId _botId;
    private readonly ITelegramBotClient _client;
    private readonly IServiceProvider _provider;
    private readonly IReadOnlyList<UpdateType> _allowedUpdates;
    private readonly BotHealthTracker _health;
    private readonly TimeSpan _shutdownTimeout;
    private readonly IHostApplicationLifetime? _lifetime;
    private readonly ILogger<BotPollingService> _logger;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _lifecycleGate = new(1, 1);

    private RunState? _run;
    private Task? _runTask;
    private bool _disposed;

    /// <summary>Gets the bot name this loop serves.</summary>
    internal string BotName { get; }

    /// <summary>Gets whether the receiver is currently running.</summary>
    internal bool IsRunning => _runTask is { IsCompleted: false };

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
    public async Task StartAsync(CancellationToken ct)
    {
        await _lifecycleGate.WaitAsync(ct);

        try
        {
            if (_runTask is { IsCompleted: false })
            {
                return;
            }

            _run = null;
            _runTask = null;

            var run = new RunState();
            var runTask = RunAsync(run);

            _run = run;
            _runTask = runTask;
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken ct)
    {
        await _lifecycleGate.WaitAsync(ct);

        try
        {
            var run = _run;
            var runTask = _runTask;

            if (run is null || runTask is null)
            {
                return;
            }

            await run.RunCts.CancelAsync();

            await runTask.WaitAsync(ct);

            if (ReferenceEquals(_runTask, runTask))
            {
                _run = null;
                _runTask = null;
            }
        }
        finally
        {
            _lifecycleGate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _run?.RunCts.Cancel();
        _lifecycleGate.Dispose();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        await StopAsync(CancellationToken.None);

        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _lifecycleGate.Dispose();
    }

    /// <summary>Runs one receive loop until it is cancelled, then drains the in-flight update.</summary>
    /// <param name="run">The state that belongs to this run.</param>
    /// <returns>A task that completes when the run has stopped.</returns>
    private async Task RunAsync(RunState run)
    {
        var dispatcher = _provider.GetRequiredKeyedService<IUpdateDispatcher>(BotName);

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

        Task? receive = null;

        try
        {
            _client.OnApiResponseReceived += responseHandler;
            receive = ReceiveLoopAsync(run, dispatcher);

            var idle = Task.Delay(Timeout.Infinite, run.RunCts.Token);
            var completed = await Task.WhenAny(receive, idle);

            if (ReferenceEquals(completed, idle))
            {
                await DrainAsync(run);
            }
        }
        finally
        {
            await run.RunCts.CancelAsync();

            if (receive is not null)
            {
                await WaitForReceiverAsync(receive);
            }

            _client.OnApiResponseReceived -= responseHandler;
            _health.Stopped(BotName);
            LogStopped(_logger, BotName);
        }
    }

    /// <summary>Waits for the receiver to finish, but never blocks shutdown on a handler that ignores cancellation.</summary>
    /// <param name="receive">The receiver loop.</param>
    /// <returns>A task that completes when the receiver has stopped or the shutdown budget expires.</returns>
    private async Task WaitForReceiverAsync(Task receive)
    {
        try
        {
            await receive.WaitAsync(_shutdownTimeout);
        }
        catch (TimeoutException)
        {
            LogReceiverAbandoned(_logger, BotName, _shutdownTimeout);
        }
        catch (OperationCanceledException)
        {
        }
    }

    /// <summary>Receives updates until the run is cancelled or a fatal error escapes the receiver.</summary>
    /// <param name="run">The state that belongs to this run.</param>
    /// <param name="dispatcher">The bot's dispatcher.</param>
    /// <returns>A task that completes when the receiver has stopped.</returns>
    private async Task ReceiveLoopAsync(RunState run, IUpdateDispatcher dispatcher)
    {
        var request = new GetUpdatesRequest
        {
            Offset = 0,
            Limit = 100,
            AllowedUpdates = [.. _allowedUpdates]
        };

        while (!run.RunCts.IsCancellationRequested)
        {
            request.Timeout = (int)_client.Timeout.TotalSeconds;

            object? response;

            try
            {
                response = await _client.SendRequest(request, run.RunCts.Token);
            }
            catch (OperationCanceledException) when (run.RunCts.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                var stopped = await HandleErrorAsync(
                    run,
                    exception,
                    HandleErrorSource.PollingError,
                    run.RunCts.Token);

                if (stopped)
                {
                    return;
                }

                continue;
            }

            if (response is not Update[] updates)
            {
                await HandleErrorAsync(
                    run,
                    new InvalidOperationException("The polling receiver returned a null update batch."),
                    HandleErrorSource.FatalError,
                    run.RunCts.Token);

                return;
            }

            run._consecutivePersistentFailures = 0;

            foreach (var update in updates)
            {
                DispatchResult result;

                try
                {
                    result = await HandleUpdateAsync(run, dispatcher, update, run.HandlerCts.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception exception)
                {
                    await HandleErrorAsync(run, exception, HandleErrorSource.HandleUpdateError, run.RunCts.Token);
                    request.Offset = update.Id + 1;
                    continue;
                }

                if (result == DispatchResult.Deferred)
                {
                    request.Offset = update.Id;

                    if (!run.RunCts.IsCancellationRequested)
                    {
                        await BackoffForDeferredAsync(run);
                    }

                    break;
                }

                request.Offset = update.Id + 1;
            }
        }
    }

    /// <summary>Backs off before re-reading an update that an ingress filter deferred.</summary>
    /// <param name="run">The state that belongs to this run.</param>
    /// <returns>A task that completes after the delay.</returns>
    private Task BackoffForDeferredAsync(RunState run)
    {
        run._consecutiveRetries++;
        var delay = PollingRetryPolicy.GetDeferredDelay(run._consecutiveRetries, Random.Shared.NextDouble());

        LogDeferred(_logger, BotName, delay);

        return Task.Delay(delay, _timeProvider, run.RunCts.Token);
    }

    /// <summary>Dispatches one received update and resets the retry counter.</summary>
    /// <param name="run">The state that belongs to this run.</param>
    /// <param name="dispatcher">The bot's dispatcher.</param>
    /// <param name="update">The received update.</param>
    /// <param name="ct">The handler cancellation token.</param>
    /// <returns>The dispatch verdict, or <see cref="DispatchResult.Deferred"/> when the run is draining.</returns>
    private async Task<DispatchResult> HandleUpdateAsync(
        RunState run,
        IUpdateDispatcher dispatcher,
        Update update,
        CancellationToken ct)
    {
        if (Volatile.Read(ref run._draining) != 0)
        {
            return DispatchResult.Deferred;
        }

        await run.HandlerGate.WaitAsync(ct);

        try
        {
            if (Volatile.Read(ref run._draining) != 0)
            {
                return DispatchResult.Deferred;
            }

            var result = await dispatcher.DispatchAsync(_botId, update, ct);

            if (result != DispatchResult.Deferred)
            {
                run._consecutiveRetries = 0;
            }

            return result;
        }
        finally
        {
            run.HandlerGate.Release();
        }
    }

    /// <summary>Waits for the in-flight update, then cancels it when the shutdown budget expires.</summary>
    /// <param name="run">The state that belongs to this run.</param>
    /// <returns>A task that completes when the drain has finished or the update was abandoned.</returns>
    private async Task DrainAsync(RunState run)
    {
        Volatile.Write(ref run._draining, 1);

        var drained = await run.HandlerGate.WaitAsync(_shutdownTimeout, CancellationToken.None);

        if (drained)
        {
            run.HandlerGate.Release();
            return;
        }

        LogDrainTimeout(_logger, BotName, _shutdownTimeout);
        await run.HandlerCts.CancelAsync();

        var released = await run.HandlerGate.WaitAsync(_shutdownTimeout, CancellationToken.None);

        if (!released)
        {
            LogDrainAbandoned(_logger, BotName);
            return;
        }

        run.HandlerGate.Release();
    }

    /// <summary>Handles a polling, update-handler or fatal error from the receiving loop.</summary>
    /// <param name="run">The state that belongs to this run.</param>
    /// <param name="exception">The error.</param>
    /// <param name="source">Where the error came from.</param>
    /// <param name="ct">The receiver's cancellation token.</param>
    /// <returns><see langword="true"/> when the polling loop should stop; otherwise <see langword="false"/>.</returns>
    private async ValueTask<bool> HandleErrorAsync(
        RunState run,
        Exception exception,
        HandleErrorSource source,
        CancellationToken ct)
    {
        if (ct.IsCancellationRequested)
        {
            return false;
        }

        switch (source)
        {
            case HandleErrorSource.HandleUpdateError:
            {
                LogUpdateFailed(_logger, BotName, exception);
                return false;
            }
            case HandleErrorSource.FatalError:
            {
                _health.Failed(BotName, _timeProvider.GetUtcNow(), DescribeFailure(exception));
                _health.Stopped(BotName);
                LogFatal(_logger, BotName, exception);
                _lifetime?.StopApplication();
                return true;
            }
            case HandleErrorSource.PollingError:
            {
                var now = _timeProvider.GetUtcNow();

                if (now - run._lastErrorAt > PollingRetryPolicy.RetryResetWindow)
                {
                    run._consecutiveRetries = 0;
                    run._consecutivePersistentFailures = 0;
                }

                run._lastErrorAt = now;
                run._consecutiveRetries++;
                run._consecutivePersistentFailures = PollingRetryPolicy.GetNextPersistentFailureCount(
                    run._consecutivePersistentFailures,
                    exception);

                _health.Failed(BotName, now, DescribeFailure(exception));

                if (exception is ApiRequestException circuit &&
                    PollingRetryPolicy.ShouldOpenCircuit(run._consecutivePersistentFailures, circuit))
                {
                    _health.Stopped(BotName);
                    LogCircuitOpened(_logger, BotName, circuit.ErrorCode, PollingRetryPolicy.CircuitBreakerThreshold);
                    _lifetime?.StopApplication();

                    return true;
                }

                var delay = PollingRetryPolicy.GetDelay(
                    run._consecutiveRetries,
                    exception,
                    Random.Shared.NextDouble());

                switch (exception)
                {
                    case ApiRequestException { ErrorCode: 401 or 403 or 409 } api:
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
                return false;
            }
            default:
                return false;
        }
    }

    /// <summary>Returns a safe failure description that never includes a token or a raw transport message.</summary>
    /// <param name="exception">The error.</param>
    /// <returns>The failure description.</returns>
    private static string DescribeFailure(Exception exception)
    {
        if (exception is ApiRequestException api)
        {
            return $"ApiRequestException {api.ErrorCode}";
        }

        var type = exception.GetType();

        return type.Name;
    }

    private sealed class RunState
    {
        internal int _draining;
        internal int _consecutiveRetries;
        internal int _consecutivePersistentFailures;
        internal DateTimeOffset _lastErrorAt = DateTimeOffset.MinValue;

        internal CancellationTokenSource RunCts { get; } = new();
        internal CancellationTokenSource HandlerCts { get; } = new();
        internal SemaphoreSlim HandlerGate { get; } = new(1, 1);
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
        EventName = "PollingPersistentFailure",
        Level = LogLevel.Error,
        Message = "Polling for bot {BotName} failed with status {ErrorCode}; retrying in {Delay}. A 401 or 403 means the token or access is invalid; a 409 means another poller is using this bot.")]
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

    [LoggerMessage(
        EventId = 10,
        EventName = "PollingReceiverAbandoned",
        Level = LogLevel.Warning,
        Message = "The receiver for bot {BotName} did not stop within {Timeout}; its run is abandoned.")]
    private static partial void LogReceiverAbandoned(ILogger logger, string botName, TimeSpan timeout);

    [LoggerMessage(
        EventId = 11,
        EventName = "PollingDeferred",
        Level = LogLevel.Debug,
        Message = "Polling for bot {BotName} deferred an update; re-reading in {Delay}.")]
    private static partial void LogDeferred(ILogger logger, string botName, TimeSpan delay);

    [LoggerMessage(
        EventId = 12,
        EventName = "PollingCircuitOpened",
        Level = LogLevel.Critical,
        Message = "Polling for bot {BotName} stopped after {FailureCount} consecutive status {ErrorCode} failures; the circuit breaker is open.")]
    private static partial void LogCircuitOpened(
        ILogger logger,
        string botName,
        int errorCode,
        int failureCount);
}
