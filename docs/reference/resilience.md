---
title: Resilience
last_reviewed: 2026-12-23
code_globs:
  - src/Trivium.Hosting/Configuration/**
  - src/Trivium.Hosting/Polling/**
  - src/Trivium.Hosting/RateLimiting/**
  - src/Trivium.Hosting/Telemetry/**
  - src/Trivium.RateLimiting/**
  - src/Trivium.AspNetCore/**
  - samples/Trivium.Sample.Postgres/**
  - samples/Trivium.Sample.Redis/**
---

# Resilience

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Hosting](../fundamental/hosting.md) · [Architecture](../fundamental/architecture.md) ·
[Observability](observability.md) · [Deduplication](deduplication.md) · [Security](security.md) ·
[Roadmap](../plan/roadmap.md)

This reference describes how to bound failures, retries, rate and blast radius. Every policy is explicit and observable;
a failed policy never silently drops an update.

## Telegram.Bot retry and 429 behavior

Configure Telegram.Bot's built-in retry for `429 Too Many Requests` responses per bot:

```csharp
trivium.AddBot("main", bot => bot
    .UsePolling()
    .WithToken(token)
    .WithTooManyRequestsRetry(retryCount: 3, retryThreshold: TimeSpan.FromSeconds(60)));
```

The defaults are three retries and a 60-second threshold. When Telegram returns `429 Too Many Requests` with
`retry_after` less than or equal to `RetryThreshold`, Telegram.Bot waits and retries automatically up to `RetryCount`
times; when `retry_after` is above the threshold or the retry count is exhausted, `ApiRequestException` surfaces to
Trivium. Polling then uses its own `retry_after` backoff below; an in-flight webhook handler reports a failure (`500`
with `Retry-After`) so Telegram retries later. `WithTooManyRequestsRetry(0, TimeSpan.Zero)` disables automatic client retry.

## Telegram Bot API limits

Telegram documents three different delivery limits for bots ([Bots FAQ](https://core.telegram.org/bots/faq#my-bot-is-hitting-limits-how-do-i-avoid-this)):

- **Per chat:** avoid sending more than one message per second; short bursts may pass, then Telegram returns `429`.
- **Per group:** at most 20 messages per minute.
- **Aggregate broadcast:** about 30 messages per second for free bots; paid broadcasts may raise this up to 1000
  messages per second.

The outbound limiter counts **all** Bot API calls sent through `ITelegramBotClient` (including edits, chat actions and
file downloads), not only `sendMessage`; a bot sending fewer than 30 messages per second stays safely under the aggregate
limit. Telegram `429` responses are still handled by the retry policy above.

## Outbound rate limiting

`Trivium.Hosting` exposes the outbound rate limiting seam: `IOutboundRateLimiter`, `OutboundRequest` and
`OutboundRateLimitResult`. Its client decorator asks the registered limiter before every Bot API call; a rejected
request never reaches Telegram and throws `TriviumRateLimitException`. Without a registered limiter, requests pass
through unchanged.

The optional `Trivium.RateLimiting` package supplies a Telegram-aware in-memory implementation, the single-process
default:

```csharp
builder.Services.AddTrivium<Trivium.Generated.TriviumApplication>(trivium =>
{
    trivium.AddBot("main", bot => bot.UsePolling().WithToken(token));
});

builder.Services.AddOutboundRateLimiting();

builder.Services.Configure<OutboundRateLimitOptions>(options =>
{
    options.AggregateLimit = 30;
    options.AggregatePeriod = TimeSpan.FromSeconds(1);
    options.PrivateChatLimit = 1;
    options.PrivateChatPeriod = TimeSpan.FromSeconds(1);
    options.GroupLimit = 20;
    options.GroupPeriod = TimeSpan.FromMinutes(1);
    options.QueueLimit = 100;
});
```

Defaults follow Telegram's free broadcast guidelines: 30 requests per second in aggregate (paid-broadcast bots can set
`AggregateLimit = 1000`), at most 1 request per second per private chat, and at most 20 requests per minute per
group/supergroup/channel target. Negative numeric chat ids and username targets use the group limit; requests without a
chat target (for example `getMe` or a file download) only use the aggregate limit. Limits are scoped per bot and use
sliding windows driven by `TimeProvider`.

Waiting requests queue asynchronously without blocking a thread; `QueueLimit` bounds how many wait, and a request that
cannot enter the queue is rejected (`QueueLimit = 0` rejects immediately). Expired per-chat windows are removed
automatically, so memory stays bounded by the chats active within their rate-limit windows. Invalid options fail at
startup with `TriviumConfigurationException`.

A horizontally scaled deployment should share the outbound budget with a custom backend:

```csharp
builder.Services.AddOutboundRateLimiting<MyRedisOutboundRateLimiter>();
```

The Redis sample implements `RedisOutboundRateLimiter` using Lua and sorted-set sliding windows. It uses the key layout
`trivium:rate_limit:{bot_id}:aggregate` and `trivium:rate_limit:{bot_id}:chat:{chat_key}`; the `{bot_id}` hash tag keeps
both keys in the same Redis Cluster slot so one script can reserve both windows atomically. The queue limit is
per-instance for a distributed backend; the shared Redis windows enforce the Telegram limits across instances.

## Broadcast guidance

Trivium intentionally ships no broadcast helper or broadcast-specific API. Sending to many chats stays application code
over `ITelegramBotClient`, paired with the outbound rate limiter:

```csharp
foreach (var recipient in recipients)
{
    ct.ThrowIfCancellationRequested();

    var message = await bot.SendMessage(recipient.ChatId, text, cancellationToken: ct);
    await deliveries.MarkSentAsync(batchId, recipient.ChatId, message.Id, ct);
}
```

The application owns the loop and its policies:

- **Pacing:** the registered outbound limiter already bounds every Bot API call by the aggregate and per-chat/group
  windows; an application can still throttle its loop with `Task.Delay` on `TimeProvider` and `ct` when it wants a lower
  ceiling or a predictable progress cadence.
- **Progress and delivery records:** persist per-recipient status (sent, failed, skipped) keyed by broadcast id, chat id
  and message id so a rerun is idempotent and can resume without sending duplicates. Report progress from those records.
- **Failures:** classify per-recipient errors (`400`/`403` blocked or invalid chat versus transient failures) and choose
  whether to continue or stop; do not blindly retry non-idempotent sends. `TriviumRateLimitException` means the limiter
  queue rejected the request before it reached Telegram, so record it for a later retry. Telegram `429` responses are
  handled by the retry policy above.
- **Cancellation:** flow `ct` into every send and delivery-record write; cancellation stops further recipients while
  records show what was already attempted.
- **Scale:** for multiple broadcaster replicas, register a shared `IOutboundRateLimiter` backend (the Redis sample is the
  reference) and partition recipients or serialize batches per bot so shared windows stay authoritative.

## Polling backoff and circuit breaker

- Transient polling errors back off exponentially from one second to sixty seconds with up to 20% jitter.
- `429 Too Many Requests` honours Telegram's `retry_after` (at least one second).
- `401`, `403` and `409` hold at the 60-second cap because an invalid token, revoked access or competing poller will not
  clear by itself. After three consecutive such failures, the circuit breaker opens: the bot is marked stopped, a
  critical `PollingCircuitOpened` event is logged, and the host is asked to shut down instead of hammering Telegram.
- Transient 5xx and network failures do not open the circuit; the health check reports the bot as degraded while its loop
  is running.
- A deferred update holds the offset and re-reads the same update with the exponential backoff schedule.

## Webhook backpressure and timeouts

These settings are configured per bot through `UseWebhook(options => ...)`:

| Option                      | Default             | Effect                                                                                                         |
| --------------------------- | ------------------- | -------------------------------------------------------------------------------------------------------------- |
| `MaxBodySizeBytes`          | 1 MiB               | Larger bodies return `413 Payload Too Large`; a lower server limit is kept.                                    |
| `MaxJsonDepth`              | 64                  | Deeper JSON returns `400 Bad Request` before dispatch; the valid range is 1..1024.                             |
| `ConcurrencyLimit`          | 0                   | `AfterProcess` admits at most this many concurrent updates; the rest get `503` and `Retry-After`.              |
| `HandlerTimeout`            | none                | Cancels the handler token after the timeout; `AfterProcess` returns `500`, queued updates log and drop.        |
| `AckMode`                   | AfterProcess        | `AfterEnqueue` returns `200` after a bounded in-memory enqueue; the queue is lossy on a crash.                 |
| `QueueCapacity`             | 1000                | Bounded enqueue capacity for `AfterEnqueue`; a full queue returns `503` and abandons the ingress claim.        |
| `RetryAfterSeconds`         | 1                   | Advisory `Retry-After` header for `409`, `500` and `503`; `0` omits it.                                        |
| `Secret` / `PreviousSecret` | required / optional | Current secret required; previous accepted only before `PreviousSecretExpiresAt`; see [Security](security.md). |
| `AllowedNetworks`           | empty               | Optional direct-peer IP allowlist; defense-in-depth behind the secret.                                         |

## Data-access failure policy

The framework issues no SQL and has no data layer. Application code owns the policy:

- Retry only idempotent reads. Use a short bounded retry around `Find`/`Exists` operations, driven by `TimeProvider` and
  cancelled by the update token.
- Do not retry writes blindly. Rely on database guarantees: unique constraints, `INSERT ... ON CONFLICT` upserts,
  compare-and-swap `WHERE version = @ExpectedVersion`, and idempotency keys. The PostgreSQL sample demonstrates these
  patterns in `samples/Trivium.Sample.Postgres/Persistence/Repositories/ConversationStateRepository.cs`.
- Instrument the operation with the application's own `ActivitySource` and `Meter` so failures and latency are visible
  on the update trace; never put chat ids, user ids or SQL text in metric labels.

### Graceful degradation

An outage can either fail the update or degrade a feature. Both are application decisions made with ordinary control
flow:

```csharp
try
{
    var state = await repository.FindAsync(key, ct);
    if (state is null)
    {
        await ctx.ReplyAsync("No flow state exists.", ct);
        return;
    }

    await ctx.ReplyAsync($"Step {state.Payload.Step}", ct);
}
catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
{
    // Fail the update (rethrow) or degrade a feature (reply with a limited response).
    await ctx.ReplyAsync("Features are temporarily limited.", ct);
}
```

Rethrowing hands the failure to `IUpdateErrorHandler`, which returns `500` for webhooks or leaves the polling offset in
place; catching it and replying with a degraded response lets the update complete. A configuration flag or middleware can
choose the policy per deployment. `tests/Trivium.Tests/Scenarios/Hosting/Resilience/GracefulDegradationTests.cs` covers both paths.

## Scaling model

- **Vertical first.** One process handles many bots; per-bot clients, options, routes, scopes and health checks isolate
  them. Use the outbound rate limiter and webhook concurrency gate to bound load; register a shared `IOutboundRateLimiter`
  backend when multiple replicas send through the same bot.
- **Horizontal scale needs shared deduplication.** The in-memory deduplicator and the `AfterEnqueue` webhook queue are
  single-process and reset on restart. Multiple replicas must use a shared `IUpdateDeduplicator` backend (the Redis
  sample is the reference), and each bot should have one poller; additional pollers receive `409` and open the polling
  circuit breaker.
- **Handlers must be idempotent.** Delivery is at-least-once; a crashed queued update, a failed handler or a dedup backend
  outage can cause duplicate delivery. Dedup degrades to duplicate deliveries, never lost updates.
- **Durable outbox is deferred beyond 1.0.** `AckMode.AfterEnqueue` acknowledges before processing and loses queued
  updates on crash; choose `AfterProcess` when Telegram must retry, or implement an application-owned durable queue.
- **No shared session state in the framework.** Conversation state belongs in the application store, partitioned per bot,
  user and chat so replicas can serve any update.
