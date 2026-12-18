# Trivium Redis sample

A reference webhook bot for shared update deduplication and shared outbound rate limiting over a Redis-compatible
server. Everything in this folder is application code: Trivium ships no Redis driver; `Trivium.Deduplication` and
`Trivium.RateLimiting` ship only the in-memory defaults.

## What it demonstrates

- `RedisUpdateDeduplicator` implementing `IUpdateDeduplicator` over Redis `SET NX PX`, `GET`, `SET XX PX` and `DEL`.
- `RedisOutboundRateLimiter` implementing `IOutboundRateLimiter` with atomic Lua sorted-set sliding windows for
  Telegram's aggregate, private-chat and group limits.
- `AddDeduplication<RedisUpdateDeduplicator>()` and `AddOutboundRateLimiting<RedisOutboundRateLimiter>()` wiring the
  shared backends for every bot and transport.
- The deduplication key layout `trivium:deduplication:{bot_id}:{update_id}`.
- Lease and window from `DeduplicationOptions` (defaults: 5 minutes and 7 days).
- An Aspire AppHost with a Redis container and the sample bot.

## Shared deduplicator

```text
trivium:deduplication:{bot_id}:{update_id}

begin     SET key "processing" NX PX <lease>  -> accepted
          on failure: GET key                -> in-progress or duplicate
complete  SET key "completed" XX PX <window>
abandon   GET key; DEL only when "processing"
```

- If the key disappears between the failed `SET NX` and `GET` (lease expiry or abandon), the claim retries a bounded
  number of times and then fails; the deduplication filter logs the failure and degrades to fail-open.
- Lease and window come from `DeduplicationOptions` (defaults: 5 minutes and 7 days).
- Keep the lease above the handler timeout.
- An expired lease is reclaimable; a completed entry lasts for the window.
- TLS and credentials come from the StackExchange.Redis connection string and are never logged.
- `StackExchange.Redis` is referenced only by this sample, never by a package under `src/`.

The sample requires `ConnectionStrings:redis`; it exits with a configuration error when Redis is not configured and
never falls back to the in-memory deduplicator.

## Shared outbound rate limiter

```text
trivium:rate_limit:{bot_id}:aggregate
trivium:rate_limit:{bot_id}:chat:{chat_key}

limit     prune entries older than the window; if any window is full, return the
          earliest retry delay; otherwise add one timestamp to every window
```

- Limits and windows come from `OutboundRateLimitOptions`: aggregate 30 per second (raise to 1000 for paid broadcasts),
  private chat 1 per second, group/supergroup/channel 20 per minute.
- Negative numeric chat ids and username targets use the group window; requests without a chat target use only the
  aggregate window.
- The `{bot_id}` hash tag keeps the aggregate and chat keys in the same Redis Cluster slot so one script reserves both
  atomically.
- Waiting requests poll until the returned retry delay elapses; `QueueLimit` bounds waiters per process for this
  distributed backend, while the Redis windows enforce the shared Telegram budget across instances.
- TLS and credentials come from the StackExchange.Redis connection string and are never logged.
- `StackExchange.Redis` is referenced only by this sample, never by a package under `src/`.

## Running the sample

With Aspire:

```bash
aspire run --project samples/Trivium.AppHost
```

The AppHost starts ephemeral Redis and PostgreSQL containers (no persisted volumes), runs the PostgreSQL migration job,
and then starts both sample services with connection strings injected as references.

Without Aspire:

```bash
ConnectionStrings__redis="localhost:6379" \
Telegram__Token="100:local-token" \
Telegram__WebhookSecret="local-webhook-secret" \
  dotnet run --project samples/Trivium.Sample.Redis
```

The host binds `Options/SampleOptions` from `Telegram` configuration; local Development placeholders come from
`appsettings.Development.json`. `ConnectionStrings:redis` is required: the sample fails to start unless Redis is
configured.

## Tests

`tests/Trivium.Sample.Tests` starts the Aspire AppHost and runs `RedisUpdateDeduplicator` against the shared
contract tests and `RedisOutboundRateLimiter` against the aggregate, private-chat, group and wait-queue tests. The
dedup tests cover concurrent delivery, lease takeover, abandon-and-retry and TTL expiry.
