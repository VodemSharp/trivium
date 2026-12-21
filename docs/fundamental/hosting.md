---
title: Hosting and transports
last_reviewed: 2026-12-19
code_globs:
  - src/Trivium.Hosting/**
  - src/Trivium.AspNetCore/**
  - samples/Trivium.Sample.Webhook/**
  - samples/Trivium.Sample.MultiBot/**
---

# Hosting and transports

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Architecture](architecture.md) · [Routing](routing.md) · [Handlers](handlers.md) ·
[Resilience](../reference/resilience.md) · [Observability](../reference/observability.md) ·
[Security](../reference/security.md) · [Docs index](../README.md)

`Trivium.Hosting` owns DI registration, bot options, the immutable bot registry, polling, command sync, webhook
management, health checks, logging and client decorators. `Trivium.AspNetCore` owns the ASP.NET Core webhook endpoint
and JSON health writer. The framework does not ship a configuration schema; applications bind their own options and
call the fluent builder, including `UseTestEnvironment()` for Telegram's test environment (`/test/` endpoints) with
a test bot token.

## Registration

```csharp
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddTrivium<Trivium.Generated.TriviumApplication>((trivium, provider) =>
{
    trivium.AddBot("main", bot => bot
        .UsePolling()
        .WithToken(token)
        .WithUsername("my_bot"));
});

builder.Services.AddTriviumHealthChecks();

var host = builder.Build();

await host.RunAsync();
```

`AddTrivium<TApplication>` has two overloads: `Action<TriviumBuilder>` and
`Action<TriviumBuilder, IServiceProvider>`. The provider overload resolves options bound with `Configure` or
configuration binding before the callback runs.

`AddBot` rejects empty or duplicate bot names with `ArgumentException`. `AddTrivium` performs the remaining startup
validation and throws `TriviumConfigurationException` for: no bots configured; a bot with no transport; an enabled bot
with no token; a malformed token; duplicate bot ids; a route with no handler; a route scoped to an unconfigured bot;
invalid webhook options; invalid webhook secrets; rotation properties set without each other; webhook management on a
non-webhook bot or with a non-HTTP(S) URL; or invalid webhook management connection/IP values.

`AddTrivium` registers:

- the generated route table and handler invoker as singletons, and the generated controller services;
- `TriviumOptions`, `IBotRegistry` and one keyed `ITelegramBotClient` and `IUpdateDispatcher` per enabled bot;
- `LoggingUpdateErrorHandler` as the default `IUpdateErrorHandler` (`TryAddSingleton`, so an application handler wins);
- `BotHealthTracker`, `BotContextAccessor`/`IBotContextAccessor` (scoped) and `IBotLifecycle`;
- hosted services in startup order: `StartupBannerService`, `BotIdentityService`, optional command sync, optional
  webhook management, polling services and the bot lifecycle.

Telegram clients are wrapped in `InstrumentedTelegramBotClient` and, when an `IOutboundRateLimiter` is registered, in
`RateLimitedTelegramBotClient`. Guards and application middleware are resolved from DI as `IUpdateGuard` and
`IUpdateMiddleware` services; hosting prepends its update log-scope middleware as the outermost stage.

## Multi-bot

```csharp
trivium.AddBot("support", bot => bot
    .UsePolling()
    .WithToken("100:secret")
    .WithUsername("support_bot"));

trivium.AddBot("shop", bot => bot
    .UseWebhook(options => options.Secret = "shop-telegram-secret")
    .WithToken("200:secret")
    .WithUsername("shop_bot"));
```

Design:

- `IBotRegistry` is immutable after startup; `BotDescriptor` carries the name, `BotId`, transport and canonical
  `Username`. Adding or removing bots requires a restart; there is no hot reload in 1.0.
- Routes are global by default; `[Bot("name")]` narrows them. `AddTrivium` validates route scopes against configured
  bots and logs a startup route inventory.
- `BotIdentityService` resolves the canonical username with `GetMe` for every enabled bot that did not call
  `WithUsername`, then materializes dispatchers so they capture the resolved name. A `GetMe` failure or missing
  username fails startup with a configuration error. Explicit usernames come from `WithUsername`.
- `ITelegramBotClient` and `IUpdateDispatcher` are keyed singletons per enabled bot. `TriviumContext.BotInfo` exposes
  the current bot's name, id and username. Each update scope exposes `IBotContextAccessor`; the dispatcher sets
  it before guards run so handlers and scoped services can partition data by `BotId` without ambient state.
- Transports are independent: one bot can poll while another uses a webhook. `IBotLifecycle` starts, stops and restarts
  one polling bot by name while the host keeps running; bots without a managed polling transport reject the call with a
  configuration error.
- Application storage includes `bot_id`; every query is scoped to one bot and cannot read across bots.

## Polling

`BotPollingService` is one restartable `IHostedService` per polling bot. The identity service runs first, so `GetMe` and
dispatcher materialization finish before the first `GetUpdates`.

- `GetUpdates` sends the generated per-bot `AllowedUpdates` set. Updates are dispatched sequentially through the keyed
  dispatcher, so polling pauses while an update is in flight and nothing buffers without bound.
- The offset belongs to Telegram and is not persisted. `Dispatched`, `Acknowledged` and `Failed` advance the offset; a
  `Deferred` vote holds the offset at that update, backs off with jitter and re-reads the batch. A `Failed` handler is
  logged and its update is not retried by polling; without dedup or idempotent handlers, polling is at-least-once.
- Polling errors retry forever: exponential backoff from 1 s to 60 s with up to 20% jitter; `429` honors `retry_after`
  (at least 1 s); `401`, `403` and `409` hold at the 60 s cap. Three consecutive persistent `401`/`403`/`409` failures
  open the circuit breaker: the bot is marked stopped, a critical `PollingCircuitOpened` event is logged, and
  `IHostApplicationLifetime.StopApplication` requests host shutdown. A fatal receiver error also stops the loop and
  requests host shutdown; the library never calls `Environment.Exit`.
- A handler exception that escapes the dispatcher is logged as a polling update failure and the offset advances.
- Shutdown stops intake, drains the in-flight update for up to `HostOptions.ShutdownTimeout`, then cancels its handler
  token. A handler that ignores cancellation is logged, and the host shutdown timeout force-stops the process.
- Optional dedup runs through the shared ingress filter on all transports; see
  [Deduplication](../reference/deduplication.md).

## Webhooks

```csharp
builder.Services.AddTrivium<Trivium.Generated.TriviumApplication>(trivium =>
    trivium.AddBot("main", bot => bot
        .UseWebhook(options => options.Secret = "a-telegram-secret")
        .WithToken("100:secret")));

builder.Services.AddTriviumWebhook();

app.MapTriviumWebhook(); // POST /trivium/bots/{botId}/updates
```

- `MapTriviumWebhook` accepts a custom route pattern containing `{botId}`; the default is
  `/trivium/bots/{botId}/updates`. It returns an endpoint convention builder for route groups, authorization policies,
  rate limiting and OpenAPI metadata, and declares the 200/400/401/403/404/409/413/415/500/503 responses.
  `AddTriviumWebhook()` must be called after `AddTrivium` when a bot uses `AckMode.AfterEnqueue` or an `AfterProcess`
  concurrency gate; it also registers the OpenAPI description provider.
- The endpoint resolves the numeric `{botId}` through `IBotRegistry`; an unknown bot, non-webhook bot or invalid id is a
  404 with no registry detail.
- `WebhookOptions.Secret` is required by startup validation. The `X-Telegram-Bot-Api-Secret-Token` header is compared
  with `CryptographicOperations.FixedTimeEquals`; a missing or empty header is 401, a mismatch is 403, and the provided
  value is never logged. `PreviousSecret` with `PreviousSecretExpiresAt` enables a bounded rotation window; each
  previous-secret acceptance is logged without the secret. Leave both unset to disable rotation.
- `WebhookOptions.AllowedNetworks` is an optional defense-in-depth list of `IPNetwork` ranges checked after the secret;
  an address outside every network is 403. IPv4-mapped addresses are normalized before matching. The direct connection
  endpoint is checked; behind a proxy configure `ForwardedHeadersMiddleware` with trusted proxies or networks.
- Requests must be `application/json`; a non-JSON content type is 415. `MaxBodySizeBytes` defaults to 1 MiB and returns
  413 when exceeded without raising a stricter server limit. `MaxJsonDepth` defaults to 64 (valid 1..1024) and deeper
  JSON returns 400 before dispatch; malformed JSON is 400 with no payload echo. Deserialization uses Telegram.Bot's
  `JsonBotSerializerContext`; no Newtonsoft.
- `AckMode.AfterProcess` (default) dispatches inline and returns 200 after the pipeline. `Failed` or a handler timeout
  returns 500 with `Retry-After`; `Deferred` returns 409; an optional `ConcurrencyLimit` returns 503 when saturated.
  `HandlerTimeout` links the handler token to host shutdown and cancels it after the timeout; the request abort token is
  not used for dispatch. Handlers must be idempotent.
- `AckMode.AfterEnqueue` runs ingress filters in the request path, enqueues into a bounded in-memory channel
  (`QueueCapacity`, default 1000) and returns 200 before processing. A full queue returns 503 and abandons the ingress
  claim. Accepted updates are at-most-once: a crash loses them and Telegram does not retry. A background dispatcher
  drains the queue with graceful shutdown and the same `HandlerTimeout`; a failed or timed-out queued update is logged
  and dropped. Use it only for loss-tolerant, idempotent work; a durable outbox is application code.
- `RetryAfterSeconds` (default 1) sets the advisory `Retry-After` header on 409, 500 and 503; 0 omits it.
- Opt-in `UseWebhookManagement` calls `SetWebhook` at startup with the configured URL, the webhook secret, allowed
  updates (management override or generated per-bot set), and optional `DropPendingUpdates`, `MaxConnections`,
  `IpAddress`, `CertificatePath` and `OverwriteExisting`. When `OverwriteExisting` is `false`, Trivium reads
  `GetWebhookInfo` first: it registers only when no webhook exists, adopts a webhook that already points at the
  configured URL without calling `SetWebhook`, and leaves a different URL untouched. When `true`, it calls `SetWebhook`
  unconditionally, replacing any existing webhook and reapplying the configured settings even when the URL is unchanged.
  `DeleteOnShutdown` deletes managed webhooks at shutdown. The URL must be HTTPS except for a loopback URL in
  Development.
- The logged remote IP is the direct connection endpoint. Trivium never parses forwarding headers itself.

The full option table and failure behavior are in [Resilience](../reference/resilience.md#Webhook%20backpressure%20and%20timeouts)
and [Security](../reference/security.md#IP%20allowlists).

## Command synchronization

```csharp
trivium.AddBot("main", bot => bot
    .UsePolling()
    .WithToken("100:secret")
    .WithCommandSync(CommandSyncMode.Replace)
    .WithCommandLanguages("de", "fr"));
```

- Opt-in per bot with `WithCommandSync`; `CommandSyncMode.None` is the default so startup never overwrites manual
  configuration. `MissingOnly` appends missing commands and leaves existing commands untouched; `Replace` sets exactly
  the generated manifest and deletes manual commands; an empty manifest deletes the scope's commands.
- Scopes use Telegram's `BotCommandScope`: default, all private chats, all group chats, all chat administrators, a
  specific chat, its administrators or a chat member. An entry without `[CommandScope]` joins every configured scope;
  `[CommandScope(BotCommandScopeType.X)]` narrows it to configured scopes of that type. Specific chat and member
  identifiers come from the configured scopes at runtime.
- The generated manifest carries command, description, scope, language, hidden and ephemeral metadata.
  `WithCommandLanguages` adds languages without explicit descriptions. `CommandHidden` entries are never sent.
- An optional `ICommandDescriptionLocalizer` resolves descriptions per `(command, language)` at startup; `null` or
  whitespace falls back to the declared description for that language, then the default description. No resx or
  `ResourceManager` dependency ships with the framework.
- Command text normalization matches routing: template whitespace is collapsed and `/command@bot` mentions are stripped
  before matching; the manifest advertises the bare command.
- Sync runs after identity resolution and before transports start, for polling and webhook bots alike. It is idempotent:
  `GetMyCommands` is compared with desired commands (including the ephemeral flag) and `SetMyCommands` is skipped when
  nothing changed. One failing scope or language logs a warning and does not stop the bot or other scopes.

## Health checks

```csharp
builder.Services.AddTriviumHealthChecks();

app.MapTriviumHealth(); // GET /health, JSON with per-check data
```

- `AddTriviumHealthChecks()` registers three checks under the `trivium` and `ready` tags:
  `trivium-bot-registry`, `trivium-bot-transports` and `trivium-bot-webhooks`.
- The registry check reports configured bots and their transports.
- The transport check reports each polling bot: healthy while running, degraded while it has consecutive polling
  failures, unhealthy when it is not running. Webhook and disabled bots are listed as unmonitored.
- The webhook check calls `GetWebhookInfo` for bots with webhook management: a missing registration or delivery error
  degrades the result, a failed query makes it unhealthy, and data carries the pending count, connection limit and last
  error date/message without the secret or webhook URL.
- `BotHealthTracker` records running state, last successful update, last failure and consecutive failures. Failure
  descriptions are sanitized classifications (`ApiRequestException 500`, `HttpRequestException`), never raw transport
  messages or tokens.
- `MapTriviumHealth` writes JSON with report status, total duration, and each check's status, description, duration and
  data; exceptions are never included. The host can replace the writer with its own `MapHealthChecks` options.

## Logging and instrumentation

- `StartupBannerService` logs the hosting assembly version, bot count, each bot's transport and route count; it never
  reads a token.
- Per-update logs are scoped with `BotId`, `BotName`, `UpdateId`, `UpdateKind` and `Route`. `AddTrivium` installs the
  scope middleware as the outermost stage; `LoggingUpdateErrorHandler` reopens the same scope for failures.
- `LoggingUpdateDispatcher` logs unknown update kinds at warning level with the update log scope before forwarding them
  to the dispatcher; a catch-all route can still handle the update, otherwise it is acknowledged and dropped.
- Telemetry, redaction and dashboard queries: [Observability](../reference/observability.md).

## Persistence boundary

```text
Trivium               IUpdateIngressFilter, IngressOutcome; no data access, no schema, no state
Trivium.Deduplication dedup filter and in-memory deduplicator: ephemeral coordination state
Trivium.RateLimiting  outbound limiter windows: ephemeral coordination state
Trivium.Hosting       registers ingress filters and the outbound limiter seam
Application           schema, migrations, stores, conversation state, shared dedup and rate limiting backends
```

- The framework never opens a database connection. There is no schema, store package or migration tool in the
  distribution.
- Dedup is coordination, not storage: it holds a bounded set of in-flight and recently handled update ids; a shared
  backend implements the same contract in application code.
- Conversation state is application code: a store, a schema and a guard. `samples/Trivium.Sample.Postgres` is the
  reference; shared dedup and outbound rate limiting backends are in `samples/Trivium.Sample.Redis`.
- Guards keep the seam honest: a state gate is an `IUpdateGuard`, so the framework never needs to know what a flow is.
- Filter semantics and key layout: [Deduplication](../reference/deduplication.md).
- Resilience policies and the scaling model: [Resilience](../reference/resilience.md).
