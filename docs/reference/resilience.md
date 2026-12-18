---
title: Resilience
last_reviewed: 2026-12-18
code_globs:
  - src/Trivium.Hosting/Configuration/**
  - src/Trivium.Hosting/Polling/**
  - src/Trivium.Hosting/RateLimiting/**
  - src/Trivium.RateLimiting/**
  - samples/Trivium.Sample.Redis/**
---

# Resilience

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Architecture](../fundamental/architecture.md) ·
[Observability](observability.md) · [Deduplication](deduplication.md) · [Roadmap](../plan/roadmap.md)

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
    options.ChatCapacity = 10_000;
});
```

Defaults follow Telegram's free broadcast guidelines: 30 requests per second in aggregate (paid-broadcast bots can set
`AggregateLimit = 1000`), at most 1 request per second per private chat, and at most 20 requests per minute per
group/supergroup/channel target. Negative numeric chat ids and username targets use the group limit; requests without a
chat target (for example `getMe` or a file download) only use the aggregate limit. Limits are scoped per bot and use
sliding windows driven by `TimeProvider`.

Waiting requests queue asynchronously without blocking a thread; `QueueLimit` bounds how many wait, and a request that
cannot enter the queue is rejected (`QueueLimit = 0` rejects immediately). `ChatCapacity` bounds the per-chat window map
in memory and evicts the oldest chat window when full. Invalid options fail at startup with
`TriviumConfigurationException`.

A horizontally scaled deployment should share the outbound budget with a custom backend:

```csharp
builder.Services.AddOutboundRateLimiting<MyRedisOutboundRateLimiter>();
```

The Redis sample implements `RedisOutboundRateLimiter` using Lua and sorted-set sliding windows. It uses the key layout
`trivium:rate_limit:{bot_id}:aggregate` and `trivium:rate_limit:{bot_id}:chat:{chat_key}`; the `{bot_id}` hash tag keeps
both keys in the same Redis Cluster slot so one script can reserve both windows atomically. The queue limit is
per-instance for a distributed backend; the shared Redis windows enforce the Telegram limits across instances.

## Polling backoff and circuit breaker

- Transient polling errors back off exponentially from one second to sixty seconds with up to 20% jitter.
- `429 Too Many Requests` honours Telegram's `retry_after` (at least one second).
- `401`, `403` and `409` hold at the 60-second cap because an invalid token, revoked access or competing poller will not
  clear by itself. After three consecutive such failures, the circuit breaker opens: the bot is marked stopped, a
  critical `PollingCircuitOpened` event is logged, and the host is asked to shut down instead of hammering Telegram.
- Transient 5xx and network failures do not open the circuit; the health check reports the bot as degraded while its loop
  is running.
- A deferred update holds the offset and re-reads the same update with the exponential backoff schedule.
