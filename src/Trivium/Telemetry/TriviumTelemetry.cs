using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Globalization;
using Trivium.Identifiers;
using Trivium.Routing;
using Trivium.Updates;

namespace Trivium.Telemetry;

/// <summary>
/// The instrumentation helpers for Trivium's built-in activities and metrics. The activity source and meter are
/// named <c>Trivium</c>; register them with <c>Trivium.OpenTelemetry</c> or your own OpenTelemetry setup.
/// </summary>
public static class TriviumTelemetry
{
    private static readonly ActivitySource _activitySource = new(ActivitySourceName);
    private static readonly Meter _meter = new(MeterName);
    private static readonly Counter<long> _updateReceivedCount = _meter.CreateCounter<long>(
        UpdateReceivedCountMetric,
        unit: "{update}",
        description: "Updates received by a dispatcher.");

    private static readonly Counter<long> _updateProcessedCount = _meter.CreateCounter<long>(
        UpdateProcessedCountMetric,
        unit: "{update}",
        description: "Updates that completed dispatch.");

    private static readonly Counter<long> _updateFailedCount = _meter.CreateCounter<long>(
        UpdateFailedCountMetric,
        unit: "{update}",
        description: "Updates whose dispatch failed.");

    private static readonly Histogram<double> _updateDuration = _meter.CreateHistogram<double>(
        UpdateDurationMetric,
        unit: "s",
        description: "Duration of one update dispatch.");

    private static readonly Histogram<double> _handlerDuration = _meter.CreateHistogram<double>(
        HandlerDurationMetric,
        unit: "s",
        description: "Duration of one handler invocation.");

    private static readonly Counter<long> _clientRequestCount = _meter.CreateCounter<long>(
        ClientRequestCountMetric,
        unit: "{request}",
        description: "Telegram Bot API requests sent by Trivium.");

    private static readonly Histogram<double> _clientRequestDuration = _meter.CreateHistogram<double>(
        ClientRequestDurationMetric,
        unit: "s",
        description: "Duration of one Telegram Bot API request.");

    private static readonly Counter<long> _deduplicationHitCount = _meter.CreateCounter<long>(
        DeduplicationHitCountMetric,
        unit: "{update}",
        description: "Updates acknowledged as duplicates by deduplication.");

    private static readonly Counter<long> _deduplicationMissCount = _meter.CreateCounter<long>(
        DeduplicationMissCountMetric,
        unit: "{update}",
        description: "Updates accepted by deduplication.");

    private static readonly Histogram<double> _deduplicationDuration = _meter.CreateHistogram<double>(
        DeduplicationDurationMetric,
        unit: "s",
        description: "Duration of one deduplication claim.");

    private static readonly UpDownCounter<long> _webhookQueueDepth = _meter.CreateUpDownCounter<long>(
        WebhookQueueDepthMetric,
        unit: "{update}",
        description: "Updates waiting in a webhook queue.");

    private const string UpdateActivityName = "trivium.update.dispatch";
    private const string HandlerActivityName = "trivium.handler.invocation";
    private const string WebhookActivityName = "trivium.webhook.request";
    private const string DeduplicationActivityName = "trivium.deduplication.claim";
    private const string ClientRequestActivityName = "trivium.client.request";

    private const string BotIdTag = "trivium.bot_id";
    private const string BotNameTag = "trivium.bot_name";
    private const string UpdateIdTag = "trivium.update_id";
    private const string UpdateKindTag = "trivium.update_kind";
    private const string RouteTag = "trivium.route";
    private const string HandlerTag = "trivium.handler";
    private const string TransportTag = "trivium.transport";
    private const string OutcomeTag = "trivium.outcome";
    private const string ClientMethodTag = "trivium.client.method";
    private const string StatusTag = "trivium.status";
    private const string DeduplicationResultTag = "trivium.deduplication.result";

    private const string UpdateReceivedCountMetric = "trivium.update.received.count";
    private const string UpdateProcessedCountMetric = "trivium.update.processed.count";
    private const string UpdateFailedCountMetric = "trivium.update.failed.count";
    private const string UpdateDurationMetric = "trivium.update.duration";
    private const string HandlerDurationMetric = "trivium.handler.duration";
    private const string ClientRequestCountMetric = "trivium.client.request.count";
    private const string ClientRequestDurationMetric = "trivium.client.request.duration";
    private const string DeduplicationHitCountMetric = "trivium.deduplication.hit.count";
    private const string DeduplicationMissCountMetric = "trivium.deduplication.miss.count";
    private const string DeduplicationDurationMetric = "trivium.deduplication.duration";
    private const string WebhookQueueDepthMetric = "trivium.webhook.queue.depth";

    /// <summary>The name of the activity source.</summary>
    public const string ActivitySourceName = "Trivium";

    /// <summary>The name of the meter.</summary>
    public const string MeterName = "Trivium";

    /// <summary>Starts the per-update activity and tags its bot, update and transport.</summary>
    /// <param name="botId">The bot identifier.</param>
    /// <param name="botName">The bot name, or <see langword="null"/> when unknown.</param>
    /// <param name="updateId">The Telegram update identifier.</param>
    /// <param name="kind">The resolved update kind.</param>
    /// <param name="transport">The transport that delivered the update.</param>
    /// <returns>The started activity, or <see langword="null"/> when no listener is enabled.</returns>
    public static Activity? StartUpdateActivity(
        BotId botId,
        string? botName,
        UpdateId updateId,
        UpdateKind kind,
        UpdateSource transport)
    {
        var activity = StartChildActivity(UpdateActivityName, ActivityKind.Internal);

        if (activity is null)
        {
            return null;
        }

        activity.SetTag(BotIdTag, botId.Value);

        if (botName is not null)
        {
            activity.SetTag(BotNameTag, botName);
        }

        activity.SetTag(UpdateIdTag, updateId.Value);
        activity.SetTag(UpdateKindTag, kind.ToString());
        activity.SetTag(TransportTag, transport.ToString());

        return activity;
    }

    /// <summary>Tags the current update activity with the matched route and handler name.</summary>
    /// <param name="activity">The update activity, or <see langword="null"/>.</param>
    /// <param name="route">The matched route.</param>
    public static void SetUpdateRoute(Activity? activity, Route route)
    {
        if (activity is null)
        {
            return;
        }

        var routeName = DescribeRoute(route);

        activity.SetTag(RouteTag, routeName);
        activity.SetTag(HandlerTag, routeName);
    }

    /// <summary>Tags the final outcome and error status on the update activity.</summary>
    /// <param name="activity">The update activity, or <see langword="null"/>.</param>
    /// <param name="outcome">The terminal outcome.</param>
    public static void CompleteUpdateActivity(Activity? activity, UpdateOutcome outcome)
    {
        if (activity is null)
        {
            return;
        }

        activity.SetTag(OutcomeTag, outcome.ToString());

        if (outcome is UpdateOutcome.Failed or UpdateOutcome.Error)
        {
            activity.SetStatus(ActivityStatusCode.Error);
        }
    }

    /// <summary>Records the received-updates counter for one dispatch.</summary>
    /// <param name="botId">The bot identifier.</param>
    /// <param name="kind">The update kind.</param>
    /// <param name="transport">The transport that delivered the update.</param>
    public static void RecordUpdateReceived(BotId botId, UpdateKind kind, UpdateSource transport)
    {
        var tags = CreateUpdateTags(botId, kind, transport);

        _updateReceivedCount.Add(1, tags);
    }

    /// <summary>Records the processed, failed and dispatch-duration metrics.</summary>
    /// <param name="botId">The bot identifier.</param>
    /// <param name="kind">The update kind.</param>
    /// <param name="transport">The transport that delivered the update.</param>
    /// <param name="outcome">The terminal outcome.</param>
    /// <param name="duration">The dispatch duration.</param>
    public static void RecordUpdateCompleted(
        BotId botId,
        UpdateKind kind,
        UpdateSource transport,
        UpdateOutcome outcome,
        TimeSpan duration)
    {
        var tags = CreateUpdateTags(botId, kind, transport, outcome);

        _updateProcessedCount.Add(1, tags);
        _updateDuration.Record(duration.TotalSeconds, tags);

        if (outcome is UpdateOutcome.Failed or UpdateOutcome.Error)
        {
            _updateFailedCount.Add(1, tags);
        }
    }

    /// <summary>Starts the handler child activity for one matched route.</summary>
    /// <param name="context">The update context.</param>
    /// <param name="route">The matched route.</param>
    /// <returns>The started activity, or <see langword="null"/> when no listener is enabled.</returns>
    public static Activity? StartHandlerActivity(TriviumContext context, Route route)
    {
        var activity = StartChildActivity(HandlerActivityName, ActivityKind.Internal);

        if (activity is null)
        {
            return null;
        }

        activity.SetTag(BotIdTag, context.Envelope.BotId.Value);

        if (context.BotInfo?.Name is { } botName)
        {
            activity.SetTag(BotNameTag, botName);
        }

        activity.SetTag(UpdateIdTag, context.Envelope.UpdateId.Value);
        activity.SetTag(UpdateKindTag, context.Envelope.Kind.ToString());
        SetUpdateRoute(activity, route);

        return activity;
    }

    /// <summary>Records the handler-duration histogram.</summary>
    /// <param name="context">The update context.</param>
    /// <param name="route">The matched route.</param>
    /// <param name="duration">The handler duration.</param>
    public static void RecordHandlerDuration(
        TriviumContext context,
        Route route,
        TimeSpan duration)
    {
        _handlerDuration.Record(
            duration.TotalSeconds,
            new KeyValuePair<string, object?>(BotIdTag, context.Envelope.BotId.Value),
            new KeyValuePair<string, object?>(UpdateKindTag, context.Envelope.Kind.ToString()),
            new KeyValuePair<string, object?>(RouteTag, DescribeRoute(route)));
    }

    /// <summary>Starts the activity that spans one webhook request.</summary>
    /// <param name="botId">The bot identifier, or zero when unresolved.</param>
    /// <param name="botName">The bot name.</param>
    /// <param name="updateId">The update identifier, or zero before parsing.</param>
    /// <returns>The started activity, or <see langword="null"/> when no listener is enabled.</returns>
    public static Activity? StartWebhookActivity(long botId, string botName, int updateId)
    {
        var activity = StartChildActivity(WebhookActivityName, ActivityKind.Server);

        if (activity is null)
        {
            return null;
        }

        activity.SetTag(BotIdTag, botId);
        activity.SetTag(BotNameTag, botName);
        activity.SetTag(UpdateIdTag, updateId);
        activity.SetTag(TransportTag, nameof(UpdateSource.Webhook));

        return activity;
    }

    /// <summary>Tags the parsed update identifier on the webhook activity.</summary>
    /// <param name="activity">The webhook activity, or <see langword="null"/>.</param>
    /// <param name="updateId">The Telegram update identifier.</param>
    public static void SetWebhookUpdateId(Activity? activity, int updateId)
    {
        activity?.SetTag(UpdateIdTag, updateId);
    }

    /// <summary>Starts a webhook activity with an explicit parent context, for queued dispatch.</summary>
    /// <param name="botId">The bot identifier.</param>
    /// <param name="botName">The bot name.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <param name="parentContext">The parent activity context captured when the update was queued.</param>
    /// <returns>The started activity, or <see langword="null"/> when no listener is enabled.</returns>
    public static Activity? StartWebhookDispatchActivity(
        BotId botId,
        string botName,
        int updateId,
        ActivityContext parentContext)
    {
        var activity = _activitySource.StartActivity(
            WebhookActivityName,
            ActivityKind.Consumer,
            parentContext);

        if (activity is null)
        {
            return null;
        }

        activity.SetTag(BotIdTag, botId.Value);
        activity.SetTag(BotNameTag, botName);
        activity.SetTag(UpdateIdTag, updateId);
        activity.SetTag(TransportTag, nameof(UpdateSource.Webhook));

        return activity;
    }

    /// <summary>Starts the deduplication claim activity.</summary>
    /// <param name="botId">The bot identifier.</param>
    /// <param name="updateId">The update identifier.</param>
    /// <returns>The started activity, or <see langword="null"/> when no listener is enabled.</returns>
    public static Activity? StartDeduplicationActivity(BotId botId, int updateId)
    {
        var activity = StartChildActivity(DeduplicationActivityName, ActivityKind.Internal);

        if (activity is null)
        {
            return null;
        }

        activity.SetTag(BotIdTag, botId.Value);
        activity.SetTag(UpdateIdTag, updateId);

        return activity;
    }

    /// <summary>Tags the deduplication outcome and records its hit/miss and duration metrics.</summary>
    /// <param name="activity">The deduplication activity, or <see langword="null"/>.</param>
    /// <param name="botId">The bot identifier.</param>
    /// <param name="outcome">The deduplication outcome.</param>
    /// <param name="duration">The claim duration.</param>
    public static void RecordDeduplicationResult(
        Activity? activity,
        BotId botId,
        DeduplicationOutcome outcome,
        TimeSpan duration)
    {
        var outcomeValue = FormatDeduplicationOutcome(outcome);

        activity?.SetTag(DeduplicationResultTag, outcomeValue);

        if (outcome is DeduplicationOutcome.Error)
        {
            activity?.SetStatus(ActivityStatusCode.Error);
        }

        KeyValuePair<string, object?>[] tags =
        [
            new(BotIdTag, botId.Value),
            new(DeduplicationResultTag, outcomeValue)
        ];

        _deduplicationDuration.Record(duration.TotalSeconds, tags);

        var outcomeCounter = outcome switch
        {
            DeduplicationOutcome.Duplicate => _deduplicationHitCount,
            DeduplicationOutcome.Accepted => _deduplicationMissCount,
            _ => null
        };

        outcomeCounter?.Add(1, tags);
    }

    /// <summary>Starts the activity that spans one Telegram Bot API client request.</summary>
    /// <param name="botId">The bot identifier.</param>
    /// <param name="botName">The bot name.</param>
    /// <param name="methodName">The Bot API method name.</param>
    /// <returns>The started activity, or <see langword="null"/> when no listener is enabled.</returns>
    public static Activity? StartClientRequestActivity(long botId, string botName, string methodName)
    {
        var activity = StartChildActivity(ClientRequestActivityName, ActivityKind.Client);

        if (activity is null)
        {
            return null;
        }

        activity.SetTag(BotIdTag, botId);
        activity.SetTag(BotNameTag, botName);
        activity.SetTag(ClientMethodTag, methodName);

        return activity;
    }

    /// <summary>Tags the client request status and records its duration metric.</summary>
    /// <param name="activity">The client request activity, or <see langword="null"/>.</param>
    /// <param name="botId">The bot identifier.</param>
    /// <param name="botName">The bot name.</param>
    /// <param name="methodName">The Bot API method name.</param>
    /// <param name="status">The client request status.</param>
    /// <param name="duration">The request duration.</param>
    public static void RecordClientRequest(
        Activity? activity,
        long botId,
        string botName,
        string methodName,
        ClientRequestStatus status,
        TimeSpan duration)
    {
        ArgumentNullException.ThrowIfNull(status);

        activity?.SetTag(StatusTag, status.Value);

        if (status.IsError)
        {
            activity?.SetStatus(ActivityStatusCode.Error);
        }

        KeyValuePair<string, object?>[] tags =
        [
            new(BotIdTag, botId),
            new(BotNameTag, botName),
            new(ClientMethodTag, methodName),
            new(StatusTag, status.Value)
        ];

        _clientRequestCount.Add(1, tags);
        _clientRequestDuration.Record(duration.TotalSeconds, tags);
    }

    /// <summary>Adjusts the webhook queue depth metric by one.</summary>
    /// <param name="botName">The bot name.</param>
    /// <param name="delta">The queue depth change.</param>
    public static void AddWebhookQueueDepth(string botName, long delta)
    {
        _webhookQueueDepth.Add(delta, new KeyValuePair<string, object?>(BotNameTag, botName));
    }

    private static Activity? StartChildActivity(string name, ActivityKind kind)
    {
        var parentContext = Activity.Current?.Context ?? default;

        return _activitySource.StartActivity(name, kind, parentContext);
    }

    private static KeyValuePair<string, object?>[] CreateUpdateTags(
        BotId botId,
        UpdateKind kind,
        UpdateSource transport,
        UpdateOutcome? outcome = null)
    {
        if (outcome is null)
        {
            return
            [
                new KeyValuePair<string, object?>(BotIdTag, botId.Value),
                new KeyValuePair<string, object?>(UpdateKindTag, kind.ToString()),
                new KeyValuePair<string, object?>(TransportTag, transport.ToString())
            ];
        }

        return
        [
            new KeyValuePair<string, object?>(BotIdTag, botId.Value),
            new KeyValuePair<string, object?>(UpdateKindTag, kind.ToString()),
            new KeyValuePair<string, object?>(TransportTag, transport.ToString()),
            new KeyValuePair<string, object?>(OutcomeTag, outcome.Value.ToString())
        ];
    }

    private static string FormatDeduplicationOutcome(DeduplicationOutcome outcome)
    {
        return outcome switch
        {
            DeduplicationOutcome.Accepted => "accepted",
            DeduplicationOutcome.Duplicate => "duplicate",
            DeduplicationOutcome.InProgress => "in_progress",
            DeduplicationOutcome.Cancelled => "cancelled",
            DeduplicationOutcome.Error => "error",
            _ => "unknown"
        };
    }

    private static string DescribeRoute(Route route)
    {
        return route.Name ?? route.Id.Value.ToString(CultureInfo.InvariantCulture);
    }
}
