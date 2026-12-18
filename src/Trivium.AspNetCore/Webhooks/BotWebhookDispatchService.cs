using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Trivium.Dispatch;
using Trivium.Telemetry;

namespace Trivium.AspNetCore.Webhooks;

/// <summary>
/// Drains the bounded webhook queue of one bot through the keyed dispatcher with the ingress already applied. Each
/// handler is bounded by the configured timeout. On shutdown the queue is completed and drained until the host's
/// shutdown timeout, then in-flight handlers are cancelled.
/// </summary>
internal sealed partial class BotWebhookDispatchService(
    string botName,
    WebhookDispatchQueue queue,
    IUpdateDispatcher dispatcher,
    TimeSpan? handlerTimeout,
    TimeProvider timeProvider,
    ILogger<BotWebhookDispatchService> logger) : IHostedService, IDisposable
{
    private readonly CancellationTokenSource _dispatch = new();

    private Task? _reader;

    /// <inheritdoc />
    public Task StartAsync(CancellationToken ct)
    {
        LogQueueIsInMemory(logger, botName);

        _reader = ReadAsync();

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken ct)
    {
        queue.Complete();

        if (_reader is not null)
        {
            try
            {
                await _reader.WaitAsync(ct);
            }
            catch (OperationCanceledException)
            {
                // The shutdown timeout expired; cancel the in-flight handler below.
                LogDrainTimedOut(logger, botName);
            }
        }

        await _dispatch.CancelAsync();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _dispatch.Cancel();
        _dispatch.Dispose();
    }

    private async Task ReadAsync()
    {
        await foreach (var item in queue.ReadAllAsync(CancellationToken.None))
        {
            using var webhookActivity = TriviumTelemetry.StartWebhookDispatchActivity(
                item.BotId,
                botName,
                item.Update.Id,
                item.ParentContext);

            CancellationTokenSource? timeout = null;
            CancellationTokenSource? linked = null;

            try
            {
                if (handlerTimeout is { } value)
                {
                    timeout = new CancellationTokenSource(value, timeProvider);
                    linked = CancellationTokenSource.CreateLinkedTokenSource(_dispatch.Token, timeout.Token);
                }

                var ct = linked?.Token ?? _dispatch.Token;
                await dispatcher.DispatchAsync(item.BotId, item.Update, IngressMode.Skip, ct);
            }
            catch (OperationCanceledException) when (_dispatch.IsCancellationRequested)
            {
                return;
            }
            catch (OperationCanceledException) when (timeout is { IsCancellationRequested: true })
            {
                LogHandlerTimedOut(logger, botName, handlerTimeout.GetValueOrDefault());
            }
            catch (Exception exception)
            {
                LogDispatchFailed(logger, botName, exception);
            }
            finally
            {
                linked?.Dispose();
                timeout?.Dispose();
            }
        }
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "WebhookDispatchFailed",
        Level = LogLevel.Warning,
        Message = "The background webhook dispatcher for bot {BotName} failed to process a queued update.")]
    private static partial void LogDispatchFailed(ILogger logger, string botName, Exception exception);

    [LoggerMessage(
        EventId = 2,
        EventName = "WebhookQueueInMemory",
        Level = LogLevel.Warning,
        Message = "Bot {BotName} uses AckMode.AfterEnqueue; the queue is in memory, so updates acknowledged before processing are lost if the process crashes and Telegram does not retry them.")]
    private static partial void LogQueueIsInMemory(ILogger logger, string botName);

    [LoggerMessage(
        EventId = 3,
        EventName = "WebhookQueueDrainTimedOut",
        Level = LogLevel.Warning,
        Message = "The webhook queue for bot {BotName} did not drain before the shutdown timeout; queued updates may be lost.")]
    private static partial void LogDrainTimedOut(ILogger logger, string botName);

    [LoggerMessage(
        EventId = 4,
        EventName = "WebhookHandlerTimedOut",
        Level = LogLevel.Warning,
        Message = "The handler for a queued update for bot {BotName} timed out after {Timeout}.")]
    private static partial void LogHandlerTimedOut(ILogger logger, string botName, TimeSpan timeout);
}
