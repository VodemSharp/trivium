using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Telegram.Bot.Types;
using Trivium.Dispatch;
using Trivium.Identifiers;
using Trivium.Telemetry;

namespace Trivium.Deduplication;

/// <summary>
/// The ingress filter that maps <see cref="IUpdateDeduplicator"/> verdicts to ingress outcomes and releases the claim
/// after dispatch. A backend failure to claim is logged and treated as <see cref="IngressOutcome.Continue"/>, so
/// delivery degrades to duplicates rather than losing updates. Completion and abandon failures are logged and left to
/// the lease, so an update is never lost because the backend could not record it as done.
/// </summary>
public sealed partial class UpdateDeduplicationFilter(
    IUpdateDeduplicator deduplicator,
    ILogger<UpdateDeduplicationFilter> logger) : IUpdateIngressFilter
{
    /// <inheritdoc />
    public async ValueTask<IngressOutcome> FilterAsync(BotId botId, Update update, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(update);

        if (update.Id <= 0)
        {
            return IngressOutcome.Continue;
        }

        using var activity = TriviumTelemetry.StartDeduplicationActivity(botId, update.Id);
        var started = Stopwatch.GetTimestamp();
        DeduplicationResult result;
        DeduplicationOutcome deduplicationOutcome;

        try
        {
            result = await deduplicator.TryBeginAsync(botId, new UpdateId(update.Id), ct);
            deduplicationOutcome = result switch
            {
                DeduplicationResult.Accepted => DeduplicationOutcome.Accepted,
                DeduplicationResult.Duplicate => DeduplicationOutcome.Duplicate,
                DeduplicationResult.InProgress => DeduplicationOutcome.InProgress,
                _ => DeduplicationOutcome.Unknown
            };
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            TriviumTelemetry.RecordDeduplicationResult(
                activity,
                botId,
                DeduplicationOutcome.Cancelled,
                Stopwatch.GetElapsedTime(started));

            throw;
        }
        catch (Exception exception)
        {
            TriviumTelemetry.RecordDeduplicationResult(
                activity,
                botId,
                DeduplicationOutcome.Error,
                Stopwatch.GetElapsedTime(started));

            LogBeginFailed(logger, botId.Value, update.Id, exception);

            return IngressOutcome.Continue;
        }

        TriviumTelemetry.RecordDeduplicationResult(
            activity,
            botId,
            deduplicationOutcome,
            Stopwatch.GetElapsedTime(started));

        return result switch
        {
            DeduplicationResult.Accepted => IngressOutcome.Continue,
            DeduplicationResult.Duplicate => IngressOutcome.Acknowledge,
            DeduplicationResult.InProgress => IngressOutcome.Defer,
            _ => throw new InvalidOperationException($"Unknown deduplication result '{result}'.")
        };
    }

    /// <inheritdoc />
    public async ValueTask CompleteAsync(BotId botId, Update update, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(update);

        if (update.Id <= 0)
        {
            return;
        }

        try
        {
            await deduplicator.CompleteAsync(botId, new UpdateId(update.Id), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            LogCompletionFailed(logger, botId.Value, update.Id, exception);
        }
    }

    /// <inheritdoc />
    public async ValueTask AbandonAsync(BotId botId, Update update, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(update);

        if (update.Id <= 0)
        {
            return;
        }

        try
        {
            await deduplicator.AbandonAsync(botId, new UpdateId(update.Id), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            LogAbandonFailed(logger, botId.Value, update.Id, exception);
        }
    }

    [LoggerMessage(
        EventId = 1,
        EventName = "DeduplicationCompletionFailed",
        Level = LogLevel.Warning,
        Message = "Could not mark update {UpdateId} for bot {BotId} as completed; the lease will expire and the update may be delivered again.")]
    private static partial void LogCompletionFailed(
        ILogger logger,
        long botId,
        int updateId,
        Exception exception);

    [LoggerMessage(
        EventId = 2,
        EventName = "DeduplicationAbandonFailed",
        Level = LogLevel.Warning,
        Message = "Could not release update {UpdateId} for bot {BotId}; a retry may stay in progress until the lease expires.")]
    private static partial void LogAbandonFailed(
        ILogger logger,
        long botId,
        int updateId,
        Exception exception);

    [LoggerMessage(
        EventId = 3,
        EventName = "DeduplicationBeginFailed",
        Level = LogLevel.Warning,
        Message = "Could not claim update {UpdateId} for bot {BotId} because the deduplication backend failed; dispatching without deduplication so the update is not lost.")]
    private static partial void LogBeginFailed(
        ILogger logger,
        long botId,
        int updateId,
        Exception exception);
}
