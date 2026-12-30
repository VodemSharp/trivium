---
title: Observability
last_reviewed: 2026-12-25
code_globs:
  - src/Trivium/Telemetry/**
  - src/Trivium.OpenTelemetry/**
  - src/Trivium.Hosting/Telemetry/**
  - src/Trivium.AspNetCore/**
  - src/Trivium.Deduplication/**
---

# Observability

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Architecture](../fundamental/architecture.md) ·
[Roadmap](../plan/roadmap.md)

Trivium emits OpenTelemetry-compatible traces, metrics and structured logs through `System.Diagnostics` and
`Microsoft.Extensions.Logging`. The framework records names, identifiers and bounded classifications only; message
content, callback payloads, file URLs, phone numbers, tokens and secrets are never recorded.

## Registration

```csharp
builder.Services
    .AddOpenTelemetry()
    .WithTriviumInstrumentation();
```

`WithTriviumInstrumentation()` registers `ActivitySource "Trivium"` and `Meter "Trivium"` with the host's OpenTelemetry
pipeline. Exporters stay the host's choice (OTLP, console, Prometheus, etc.). `Trivium.OpenTelemetry` references the
OpenTelemetry SDK and hosting abstractions; the core packages depend only on `System.Diagnostics`.

## Traces

The activity source is `Trivium`. One update produces one `trivium.update.dispatch` activity; webhook, handler,
deduplication and Telegram calls are child spans sharing its trace id.

| Activity                      | Kind              | Emitted by                                                   | Tags                                                                                                                                                                                  |
| ----------------------------- | ----------------- | ------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `trivium.webhook.request`     | Server / Consumer | Webhook endpoint (`Server`) and queued dispatch (`Consumer`) | `trivium.bot_id`, `trivium.bot_name`, `trivium.update_id`, `trivium.transport`                                                                                                        |
| `trivium.update.dispatch`     | Internal          | Dispatcher, once per update                                  | `trivium.bot_id`, `trivium.bot_name`, `trivium.update_id`, `trivium.update_kind`, `trivium.route`, `trivium.handler`, `trivium.transport`, `trivium.outcome`                          |
| `trivium.handler.invocation`  | Internal          | Matched handler (including fallback)                         | `trivium.bot_id`, `trivium.bot_name`, `trivium.update_id`, `trivium.update_kind`, `trivium.route`, `trivium.handler`                                                                  |
| `trivium.deduplication.claim` | Internal          | Deduplication ingress filter                                 | `trivium.bot_id`, `trivium.update_id`, `trivium.deduplication.result` (rendered from `DeduplicationOutcome`: `accepted`, `duplicate`, `in_progress`, `error`, `cancelled`, `unknown`) |
| `trivium.client.request`      | Client            | Instrumented `ITelegramBotClient` decorator                  | `trivium.bot_id`, `trivium.bot_name`, `trivium.client.method`, `trivium.status` (rendered from `ClientRequestStatus`: `ok`, `cancelled`, `error`, or API error code)                  |

`trivium.route` and `trivium.handler` are omitted when no route matched. Both carry the generated handler name (or the
route identifier for table-driven tests). `trivium.outcome` is the name of `UpdateOutcome`: `Dispatched`, `Acknowledged`, `Deferred`, `Failed`, `Cancelled`
or `Error`. Unknown update kinds are logged and routed to the fallback when one exists. For `AfterEnqueue`, the queued update carries the webhook activity context and resumes the trace
in the background dispatcher.

### Application spans

Trivium does not instrument application persistence; data access belongs to the application layer. An application that
wants repository spans or latency metrics creates its own `ActivitySource` and `Meter` and registers them with its
OpenTelemetry pipeline. Activities started inside a handler parent under `trivium.handler.invocation` through `Activity.Current`;
keep operation names bounded and never use chat ids, user ids or SQL text as metric labels.

## Metrics

The meter is `Trivium`. Metric labels are bounded: no chat id, user id, message id, text, callback data or URL is ever a
label. `trivium.bot_id`, update kind, route, method, outcome and status are bounded by configuration or route count.

| Metric                             | Type          | Unit        | Labels                                                                          |
| ---------------------------------- | ------------- | ----------- | ------------------------------------------------------------------------------- |
| `trivium.update.received.count`    | Counter       | `{update}`  | `trivium.bot_id`, `trivium.update_kind`, `trivium.transport`                    |
| `trivium.update.processed.count`   | Counter       | `{update}`  | `trivium.bot_id`, `trivium.update_kind`, `trivium.transport`, `trivium.outcome` |
| `trivium.update.failed.count`      | Counter       | `{update}`  | `trivium.bot_id`, `trivium.update_kind`, `trivium.transport`, `trivium.outcome` |
| `trivium.update.duration`          | Histogram     | `s`         | `trivium.bot_id`, `trivium.update_kind`, `trivium.transport`, `trivium.outcome` |
| `trivium.handler.duration`         | Histogram     | `s`         | `trivium.bot_id`, `trivium.update_kind`, `trivium.route`                        |
| `trivium.client.request.count`     | Counter       | `{request}` | `trivium.bot_id`, `trivium.bot_name`, `trivium.client.method`, `trivium.status` |
| `trivium.client.request.duration`  | Histogram     | `s`         | `trivium.bot_id`, `trivium.bot_name`, `trivium.client.method`, `trivium.status` |
| `trivium.deduplication.hit.count`  | Counter       | `{update}`  | `trivium.bot_id`, `trivium.deduplication.result`                                |
| `trivium.deduplication.miss.count` | Counter       | `{update}`  | `trivium.bot_id`, `trivium.deduplication.result`                                |
| `trivium.deduplication.duration`   | Histogram     | `s`         | `trivium.bot_id`, `trivium.deduplication.result`                                |
| `trivium.webhook.queue.depth`      | UpDownCounter | `{update}`  | `trivium.bot_name`                                                              |

Deduplication hits count `duplicate` results; misses count `accepted` results. `in_progress` and `error` appear only in
`trivium.deduplication.duration`.

## Logs

Trivium uses source-generated `LoggerMessage` methods and structured scopes with the keys `BotId`, `BotName`,
`UpdateId`, `UpdateKind` and `Route`. Log events never include message text, captions, callback payloads, file URLs,
phone numbers, tokens or secrets. There is no framework debug logging of payload content; if an application adds debug
logging it must explicitly opt in and redact secrets and personal data itself.

## Sample queries

```promql
# Updates received per second by bot
sum by (trivium_bot_id) (rate(trivium_update_received_count_total[5m]))

# Failure ratio per update kind
sum(rate(trivium_update_failed_count_total[5m])) by (trivium_update_kind)
  / clamp_min(sum(rate(trivium_update_processed_count_total[5m])) by (trivium_update_kind), 1e-9)

# Dispatch and handler latency (seconds)
histogram_quantile(0.95, sum(rate(trivium_update_duration_seconds_bucket[5m])) by (le, trivium_transport))
histogram_quantile(0.95, sum(rate(trivium_handler_duration_seconds_bucket[5m])) by (le, trivium_route))

# Telegram API status mix
sum by (trivium_client_method, trivium_status) (rate(trivium_client_request_count_total[5m]))

# Deduplication hit ratio
sum(rate(trivium_deduplication_hit_count_total[5m])) / clamp_min(sum(rate(trivium_deduplication_hit_count_total[5m])) + sum(rate(trivium_deduplication_miss_count_total[5m])), 1e-9)

# Webhook queue depth
max by (trivium_bot_name) (trivium_webhook_queue_depth)
```

A Grafana dashboard can plot these expressions directly; trace panels should filter by `trivium.update_id` to follow one
update across webhook/polling, route, handler and Telegram calls. Trace filtering by `trivium.update_id` is safe
because update ids stay in traces and logs, never in metric labels.

> **Rendered examples:** the Nuxt operations guide (`site/app/pages/operations/observability.vue`) renders these
> dashboard queries as static SVG charts with illustrative sample data alongside the PromQL. The sample queries above
> remain the canonical source for those visuals.

## Redaction tests

`tests/Trivium.Tests/Scenarios/AspNetCore/Webhooks/WebhookTelemetryTests.cs` sends a payload containing tokens, secrets, a phone number, a
callback-like token and a file URL, then asserts that no captured log entry, activity tag or metric tag contains any of
them. `tests/Trivium.Tests/Scenarios/Core/Telemetry/TriviumTelemetryTests.cs` covers activity tags, metric names and labels;
`tests/Trivium.Tests/Scenarios/Hosting/Telemetry/TelegramClientDecoratorTests.cs` covers Telegram request spans and statuses.
