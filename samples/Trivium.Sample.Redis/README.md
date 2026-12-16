# Trivium Redis sample

A reference webhook bot for shared update deduplication over a Redis-compatible server. Everything in this folder is
application code: Trivium ships no Redis driver and `Trivium.Deduplication` ships only the in-memory default.

## What it demonstrates

- `RedisUpdateDeduplicator` implementing `IUpdateDeduplicator` over Redis `SET NX PX`, `GET`, `SET XX PX` and `DEL`.
- `AddDeduplication<RedisUpdateDeduplicator>()` wiring the shared backend for every transport.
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
contract tests. The tests cover the same semantics as the in-memory backend, including concurrent delivery, lease
takeover, abandon-and-retry and TTL expiry.
