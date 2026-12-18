---
title: Resilience
last_reviewed: 2026-12-18
code_globs:
  - src/Trivium.Hosting/RateLimiting/**
  - src/Trivium.RateLimiting/**
  - samples/Trivium.Sample.Redis/**
---

# Resilience

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Architecture](../fundamental/architecture.md) ·
[Observability](observability.md) · [Deduplication](deduplication.md) · [Roadmap](../plan/roadmap.md)

This reference describes outbound rate limiting and the Telegram Bot API limits it mirrors. A limit is explicit and
fails loudly with `TriviumRateLimitException` when its wait queue is full.

## Telegram Bot API limits

Telegram documents three different delivery limits for bots ([Bots FAQ](https://core.telegram.org/bots/faq#my-bot-is-hitting-limits-how-do-i-avoid-this)):

- **Per chat:** avoid sending more than one message per second; short bursts may pass, then Telegram returns `429`.
- **Per group:** at most 20 messages per minute.
- **Aggregate broadcast:** about 30 messages per second for free bots; paid broadcasts may raise this up to 1000
  messages per second.

The outbound limiter counts **all** Bot API calls sent through `ITelegramBotClient` (including edits, chat actions and
file downloads), not only `sendMessage`; a bot sending fewer than 30 messages per second stays safely under the aggregate
limit. Telegram `429` responses still surface through `Telegram.Bot` as usual.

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
