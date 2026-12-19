---
title: Security
last_reviewed: 2026-12-20
code_globs:
  - src/Trivium.AspNetCore/**
  - src/Trivium.Hosting/Configuration/**
  - src/Trivium.Hosting/Logging/**
  - src/Trivium.Hosting/RateLimiting/**
  - src/Trivium.RateLimiting/**
  - src/Trivium/WebApps/**
  - src/Trivium/Telemetry/**
  - samples/Trivium.Sample.Postgres/**
  - samples/Trivium.Sample.Redis/**
---

# Security

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Architecture](../fundamental/architecture.md) ·
[Hosting and transports](../fundamental/hosting.md) · [Handlers](../fundamental/handlers.md) ·
[Routing](../fundamental/routing.md) · [Observability](observability.md) · [Resilience](resilience.md) ·
[Quality gates](../fundamental/quality.md)

This page states the trust boundaries, the controls Trivium enforces, the security work that remains application code and
the retention rules for repository samples. Exact webhook options and failure behavior live in
[Hosting and transports](../fundamental/hosting.md#Webhooks) and [Resilience](resilience.md); the change checklist lives
in [Quality gates](../fundamental/quality.md#Security%20checklist).

## Trust boundaries

| Boundary                    | Untrusted input                             | Trivium enforces                                                         | Application owns                                                                 |
| --------------------------- | ------------------------------------------- | ------------------------------------------------------------------------ | -------------------------------------------------------------------------------- |
| Telegram → webhook endpoint | Forged, replayed or oversized HTTP requests | Secret header check, request limits, IP allowlist, fixed error responses | Secret configuration, TLS, trusted-proxy setup and rotation schedule             |
| Telegram update → handler   | Valid update requesting an unauthorized act | Routing, guard evaluation and no guard fallback                          | Authorization rules (`IUpdateGuard`); no built-in role or permission model       |
| Client → callback data      | Client-controlled callback payloads         | Bounded, versioned generated codecs and handled decode failures          | Keeping secrets and sensitive PII out of payloads; re-checking state in handlers |
| Mini App client → host      | Forged, replayed or expired `initData`      | Constant-time HMAC validation, shape checks and auth-date checks         | Session expiry, application authorization and bot-token configuration            |
| Host → Telegram API         | Token disclosure and request floods         | Internal token storage, redacted telemetry and limiter/retry seams       | Secret storage, handling rate-limit exceptions and redacting application logging |
| Application storage         | Cross-bot access, injection and PII growth  | No data layer; per-update scope exposes the current bot identity         | Parameterized SQL, bot-scoped queries, database TLS, retention and backups       |

## Framework guarantees

- **Secrets and error detail.** Bot tokens are stored on internal `BotOptions` and are never written to logs, activities,
  metrics, health data, startup banners or exception messages. Configuration errors name the bot and never include the
  token secret. Webhook secret rejection logs only the bot id, remote IP and reason; the supplied secret is never logged.
- **Webhook ingress.** `UseWebhook` requires a valid `Secret` at startup (1–256 characters from `A-Z`, `a-z`, `0-9`,
  `_`, `-`). The `X-Telegram-Bot-Api-Secret-Token` header is compared with `CryptographicOperations.FixedTimeEquals`; a
  missing or empty header returns `401`, a mismatch returns `403`, and both stop before dispatch. `PreviousSecret` with
  `PreviousSecretExpiresAt` is accepted only before the deadline for a bounded rotation window.
- **Request limits and responses.** `MaxBodySizeBytes` defaults to 1 MiB (`413`), requests must be `application/json`
  (`415`), and `MaxJsonDepth` defaults to 64 (`400` for deeper input). Responses are fixed status codes with an advisory
  `Retry-After`; exception text, tokens, URLs, SQL and stack traces are not returned. Health data uses sanitized failure
  classifications and never includes exceptions or webhook URLs.
- **Callback data.** `[CallbackData]` payloads are self-describing wire data, not trusted state. Generated encoders
  enforce the 64-byte limit at runtime and throw `CallbackDataTooLargeException` when exceeded. Generated decoders carry
  and check the version byte, decode only the generated type shape and report malformed or unsupported-version input as
  handled decode failures. See [Handlers](../fundamental/handlers.md#Callback%20data).
- **Mini App `initData`.** `WebAppInitDataValidator.Validate` verifies the Bot API HMAC with the `WebAppData` key,
  compares signatures with `CryptographicOperations.FixedTimeEquals`, rejects malformed and duplicate fields, and rejects
  future-dated and expired payloads. See [Telegram coverage](telegram-coverage.md#Helper%20surface).
- **Authorization seam.** Guards run before middleware; a denied route does not execute and does not fall through to
  another route, default route or unfiltered list. Trivium ships the seam, not an authorization policy. See
  [Routing](../fundamental/routing.md#Guards%20and%20middleware).
- **No storage layer.** The framework ships no schema, stores, migrations or state API and keeps no user data between
  updates. Application data access, encryption and retention remain the application's responsibility.

## Application responsibilities

- Supply tokens and webhook secrets through environment variables, a secret store or `dotnet user-secrets`; never commit
  them. The tracked `appsettings.Development.json` files contain local placeholders only.
- Rotate webhook secrets by deploying the new secret with a bounded `PreviousSecret` window, updating Telegram with
  `setWebhook`, then removing the previous-secret settings after expiry. When using webhook management with an existing
  webhook, configure `OverwriteExisting` as needed so startup actually calls `SetWebhook`.
- Implement authorization with `IUpdateGuard` or route guard attributes. The framework ships no roles, permissions or
  policy engine.
- Treat callback data and `initData` as untrusted input even when Trivium validates their shape and signature. Keep
  secrets and sensitive personal data out of callback payloads, and enforce application session expiry for Mini Apps.
- Scope queries to `bot_id`, use parameterized SQL, enable database TLS where supported, define retention and deletion,
  and include backups in the retention policy. `samples/Trivium.Sample.Postgres` and `samples/Trivium.Sample.Redis`
  demonstrate application-owned patterns.
- Do not log message content, captions, callback payloads, file URLs or phone numbers. Any debug logging of payload content
  is explicit opt-in and remains the application's responsibility to redact.

## IP allowlists

`WebhookOptions.AllowedNetworks` optionally restricts delivery to configured networks. It is defense-in-depth behind the
secret and never replaces it. The check uses the direct connection remote address; behind a proxy, configure
`ForwardedHeadersMiddleware` with trusted proxies or networks first. Requests outside the allowlist or with no remote
address receive `403`.

## PII and retention policy

### Framework

Trivium has no schema, stores, migrations or state API and keeps no user data between updates. Log scopes, activities
and metrics carry bot/update identifiers and bounded classifications only; message text, captions, callback payloads,
file URLs and phone numbers are never logged or tagged at any level by default. Application debug logging of payload
content is explicit opt-in and remains the application's responsibility to redact.

### PostgreSQL sample

`samples/Trivium.Sample.Postgres` stores only what the sample flow needs:

| Column / data                               | Why it is stored                                                          | Retention and deletion                                                          |
| ------------------------------------------- | ------------------------------------------------------------------------- | ------------------------------------------------------------------------------- |
| `bot_id`, `user_id`, `chat_id`, `state_key` | Per-bot, per-user, per-chat flow partition and optimistic-concurrency key | Deleted by `/cancel` (`DeleteAsync`), or by `PurgeAsync(olderThan)` / SQL purge |
| `payload` (JSONB)                           | Minimal flow state: step and status only                                  | Same as the row; no message content or phone numbers are stored                 |
| `version`, `created_at`, `updated_at`       | Optimistic concurrency and age-based purge                                | Updated on each write; purged with the row                                      |

There is no automatic expiry in the framework or sample: the application chooses a retention window. The documented
retention example deletes rows whose `updated_at` is older than 30 days:

```sql
DELETE FROM app.conversation_states
WHERE updated_at < now() - interval '30 days';
```

A scheduled job can call `ConversationStateRepository.PurgeAsync(olderThan, ct)` or the same parameterized SQL. Backups
follow the database's retention policy; deletion from the live table must be reflected in backup expiry. If an
application stores additional PII in a payload, it must minimize the fields, document why they are stored, define a
retention period and provide a deletion path. The `updated_at` index keeps purges cheap.

### Redis samples

`Trivium.Sample.Redis` stores only `bot_id`, `update_id` and a processing/completed marker under
`trivium:deduplication:{bot_id}:{update_id}`, plus outbound rate limit timestamps under
`trivium:rate_limit:{bot_id}:aggregate` and `trivium:rate_limit:{bot_id}:chat:{chat_key}`. Dedup processing entries expire
after the lease (default five minutes), completed entries after the dedup window (default seven days), and rate limit
windows expire after their configured period; no PII is stored.

### Mini App `initData`

`WebAppInitDataValidator.Validate` validates client-supplied `initData` statelessly and returns a typed snapshot. Trivium
does not persist it; applications should not store more fields than their session needs and should enforce their own
session expiry.

## Verification and supply chain

- Redaction tests cover logs, traces and metrics (`WebhookTelemetryTests`, `TriviumTelemetryTests`,
  `TelegramClientDecoratorTests`), and `/health` is asserted secret-free in `WebhookSampleTests`.
- Secret validation, rotation, limits, guards, callback codecs, `initData` validation and bot scoping are covered by the
  test projects; the coverage matrix lives in [Testing](../fundamental/testing.md#Coverage%20matrix).
- **Dependencies:** GitHub dependency review fails on high severity in pull requests; CodeQL analyzes C# on push, pull
  request and weekly schedule; GitGuardian scans commits for secrets; builds use central pinned package versions.
- Re-run scans when adding a dependency; never merge with a high/critical finding open.
