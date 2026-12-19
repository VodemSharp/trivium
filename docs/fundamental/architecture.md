---
title: Architecture
last_reviewed: 2026-12-19
code_globs:
  - src/Trivium/**
  - src/Trivium.Hosting/**
  - src/Trivium.AspNetCore/**
  - src/Trivium.Deduplication/**
  - src/Trivium.RateLimiting/**
  - src/Trivium.OpenTelemetry/**
---

# Architecture

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Routing](routing.md) · [Handlers](handlers.md) ·
[Generator](generator.md) · [Hosting](hosting.md) · [Packages](../reference/packages.md) ·
[Observability](../reference/observability.md) · [Security](../reference/security.md)

## Goals

1. Turn one Telegram update into exactly one handler invocation with deterministic semantics.
2. Make handler registration compile-time checked and reflection-free.
3. Support polling and webhooks equally, including many bots in one process.
4. Keep persistence out of the framework: the core stores nothing, and schema, stores, migrations and conversation state
   belong to the application. Authorization belongs to the application too: the core ships guards, not roles or
   permissions.
5. Stay AOT/trimming-safe by keeping reflection and trim-hostile patterns out of the runtime path; this is a code-health
   rule, not a Native AOT release promise.

## Non-goals

- Wrapping every Bot API method. `Telegram.Bot` already does that.
- A payment, gift, story or business-workflow framework.
- An ORM, admin UI or multi-tenant SaaS control plane.
- Runtime handler discovery or plugin loading.

## Package graph

```text
Trivium            core: contexts, routes, dispatch, guards, ingress filters,
                   IngressOutcome                (Telegram.Bot + DI abstractions)
├── Trivium.Hosting          DI, polling, multi-bot, health, filter registration
│   ├── Trivium.Deduplication    dedup filter, in-memory default, AddDeduplication()
│   ├── Trivium.RateLimiting     Telegram-aware outbound limiter, AddOutboundRateLimiting()
│   └── Trivium.AspNetCore       webhook endpoint, secret, limits, health
├── Trivium.OpenTelemetry    ActivitySource, Meter, instrumentation helpers
└── Trivium.Testing          fake client, update builders, test host

Trivium.Generators  compile-time only; referenced by user projects
Your application    owns schema, stores, migrations and conversation state
```

Dependency rules:

- `Trivium` references `Telegram.Bot` and `Microsoft.Extensions.DependencyInjection.Abstractions` — the scope
  contract, not a container — and not hosting, ASP.NET Core, telemetry, any database driver or dedup policy.
- `Trivium.Deduplication` and `Trivium.RateLimiting` may reference `Trivium.Hosting` and `Microsoft.Extensions.*`; no
  server client, no database driver.
- `Trivium.Hosting` may reference `Trivium` and `Microsoft.Extensions.*`; it knows the outbound limiter seam
  (`IOutboundRateLimiter`) but no Telegram-aware policy.
- `Trivium.AspNetCore` may reference `Trivium.Hosting` and ASP.NET Core; never `Trivium.Deduplication` or
  `Trivium.RateLimiting`.
- `Trivium.Generators` references Roslyn only; it must not reference `Microsoft.CodeAnalysis.Workspaces`.
- No framework project under `src` references Npgsql, Dapper, a database provider or a migration tool. Template content
  is generated application code and may include the optional PostgreSQL scaffold.
- These rules are enforced by architecture tests; the full package table is in
  [Packages](../reference/packages.md).

Ingress filters are core — the dispatcher runs them before routing — but a filter implementation is policy. Dedup ships
in `Trivium.Deduplication`; `Trivium` only knows `IUpdateIngressFilter` and the outcome a filter returns. The filter
contract also has no-op `CompleteAsync` and `AbandonAsync` hooks: the dispatcher completes a claim after a successful
dispatch and abandons it on failure, cancellation or a rejected enqueue. The hooks carry no dedup policy. A shared
backend is application code implementing `IUpdateDeduplicator`. The key layout, lease and window rules are in
[Deduplication](../reference/deduplication.md).

Outbound rate limiting uses the same split. `Trivium.Hosting` exposes the client decorator seam (`IOutboundRateLimiter`,
`OutboundRequest`, `OutboundRateLimitResult`) before every Bot API call; `Trivium.RateLimiting` ships the single-process
Telegram-aware implementation and `AddOutboundRateLimiting()`. A shared backend implements `IOutboundRateLimiter` in
application code (the Redis sample is the reference); it is never referenced by a package under `src`. See
[Resilience](../reference/resilience.md).

## Runtime pipeline

```text
 ┌──────────────┐     ┌──────────────┐     ┌─────────────────┐
 │ Polling loop │     │  Webhook     │     │  In-process     │
 │ (Background) │     │  endpoint    │     │  test dispatch  │
 └──────┬───────┘     └──────┬───────┘     └────────┬────────┘
        └────────────────────┼──────────────────────┘
                             ▼
                  ┌─────────────────────┐
                  │  IUpdateIngress     │  ingress filters before routing
                  │  (IngressMode.Run)  │  (skipped for queued webhooks)
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │  Update envelope    │  resolve kind, actor, chat
                  │  + route matcher    │  kind → exact → template → default → fallback
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │  Update scope       │  create IServiceScope and context
                  │  + global guards    │  deny = stop, never fallback
                  │  + route guards     │
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │  Middleware chain   │  log scope outermost, then app middleware
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │  Generated invoker  │  direct call, no reflection
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │  IUpdateErrorHandler│  classify and report escaped failures
                  └─────────────────────┘
```

Properties:

- **One scope per update.** Scoped services are created only after a route matches and live for that dispatch.
- **Dedup is transport-agnostic.** Polling, webhooks and in-process dispatch share `IUpdateIngressFilter`; the filter
  ships in `Trivium.Deduplication` and is enabled with `AddDeduplication()`, so it then runs on every transport. The
  polling offset remains the primary acknowledgement.
- **No match is not an error.** When no route matches, the dispatcher returns `DispatchResult.Dispatched` without
  creating a scope or invoking a handler; transports acknowledge the update.
- **Every dispatch returns a verdict.** `DispatchResult.Dispatched` means the update ran through the pipeline, was
  deliberately skipped because no route matched, or was denied by a guard. `Acknowledged` means an ingress filter handled
  the update elsewhere; `Deferred` means it cannot run now; `Failed` means the configured error handler handled a
  pipeline failure. Telemetry records the terminal `UpdateOutcome` (`Dispatched`, `Acknowledged`, `Deferred`, `Failed`,
  `Cancelled` or `Error`).
- **One route per update.** Fan-out is not supported; compose multiple concerns inside the handler or through
  middleware.
- **No mutable global state.** The route table, registry and options are immutable after startup.
- **Cancellation everywhere.** Host shutdown and per-handler timeouts flow into the handler token. The webhook's
  request abort token does not: a transport timeout must not cancel work whose reply is sent through
  `ITelegramBotClient`. The webhook request abort token covers body parsing only.
- **Errors never escape the loop.** Exceptions from guards, middleware or handlers are reported to the configured error
  handler; filter, envelope and matcher failures escape to the transport. `OperationCanceledException` is never reported
  as an error.

## Update and context model

`UpdateEnvelope.Create(botId, update, source, receivedAt, rawJson)` resolves one Telegram update:

| Member       | Meaning                                                                                |
| ------------ | -------------------------------------------------------------------------------------- |
| `BotId`      | Numeric id parsed from the bot token                                                   |
| `UpdateId`   | Validated positive update id                                                           |
| `Update`     | The original `Telegram.Bot.Types.Update`                                               |
| `Kind`       | `UpdateKind`, projected from `Update.Type`; unknown values map to `UpdateKind.Unknown` |
| `Actor`      | `UserActor` or `ChatActor`, or `null` when the update kind has no acting identity      |
| `Chat`       | The conversation chat, or `null` when the update has none                              |
| `ReceivedAt` | `DateTimeOffset` stamped from the injected `TimeProvider`                              |
| `Source`     | `UpdateSource`: `Polling`, `Webhook` or `InProcess`                                    |
| `RawJson`    | Optional raw payload captured by a transport                                           |

Malformed payloads and contradictory actor fields throw `MalformedUpdateException`. Actor and chat resolution is
implemented for every update kind in [Telegram coverage](../reference/telegram-coverage.md). Payload types are exposed
by `UpdateKind.TryGetPayloadType`; the generator mirrors that mapping so handler parameter typing cannot drift.

`TriviumContext` is a sealed class passed through async boundaries. It exposes the resolved `Envelope`, the bot's
`ITelegramBotClient` as `BotClient`, the update's `IServiceProvider` as `Services`, the `CancellationToken`, the
optional `Match` (`Route`, `Parameters`, `Arguments`, `Quality`), the current `BotInfo`, and the `Items` bag for
middleware and handler coordination. `Parameters` and `Arguments` return empty values when no match exists. The context
never re-exposes payloads: handlers receive the typed payload as a parameter, and middleware reads `Envelope.Update` when
it needs a specific payload.

The context helpers are deliberately minimal — they resolve the update's chat, message or query identifiers, validate
that the update supports the operation, and carry only the essential payload; every advanced Bot API option stays on
`BotClient`. A helper whose update cannot support it throws `InvalidOperationException` before calling Telegram.
Telegram API failures are never swallowed: `ApiRequestException` propagates unchanged. The HTML helpers delegate parsing to
Telegram.Bot's `SendHtml`/`EditHtml` helpers, and `DownloadFileAsync` enforces its byte limit before and during the
download. The full helper list is in [Telegram coverage](../reference/telegram-coverage.md#Helper%20surface).

The context's `CancellationToken` is the token the dispatcher passes to guards, the error handler and the handler;
middleware reads it from the context, and the helpers take it explicitly so a handler can pass a narrower token for its
own calls.

## Error handling

```csharp
public interface IUpdateErrorHandler
{
    ValueTask HandleAsync(TriviumContext ctx, Exception exception, CancellationToken ct);
}
```

Classification:

| Failure                                                    | Treatment                                                                                           |
| ---------------------------------------------------------- | --------------------------------------------------------------------------------------------------- |
| `OperationCanceledException`                               | Propagates as cancellation; telemetry records `Cancelled`; never reported as an error.              |
| `ApiRequestException` (Telegram)                           | Reported to the error handler; logs status/description, never the token.                            |
| `CallbackDataDecodeException` with a fallback route        | Invokes the table's fallback route; guards and middleware are not re-run for the fallback.          |
| `CallbackDataDecodeException` without a fallback           | Reported to the error handler.                                                                      |
| Guard, middleware or handler exception                     | Reported to the error handler; returns `DispatchResult.Failed` when an error handler is configured. |
| Application data access exception                          | Handled by application policy or the error handler; the framework retries nothing automatically.    |
| Throw from an ingress filter, envelope creation or matcher | Escapes to the transport; there is no update context yet.                                           |

When no `IUpdateErrorHandler` is configured, escaped exceptions rethrow. `Trivium.Hosting` registers
`LoggingUpdateErrorHandler` through `TryAddSingleton`, so an application handler registered earlier wins.
`LoggingUpdateErrorHandler` logs the bot, update, matched route and exception through source-generated `LoggerMessage`
methods and a structured update scope.

No `async void`. No fire-and-forget without an explicit supervisor and error path.

## Versioning and compatibility

- There is no public release before 1.0. The public API is frozen at 1.0 and follows SemVer afterwards.
- The public API snapshot (`PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`) is reviewed at every milestone;
  changes before 1.0 are allowed but intentional.
- `[Obsolete]` APIs get at least one minor release of notice and an analyzer warning after 1.0.
- Generated code is not part of the public API contract; only the attributes and runtime types are.

## Deliberate simplifications

These are choices, not omissions:

- One handler per update. Fan-out is not supported; compose handlers explicitly when one update has multiple concerns.
- No runtime plugin loading or assembly scanning at startup beyond the generated registration.
- No built-in durable queue/outbox in 1.0.
- No database layer: schema, migrations, stores and conversation state belong to the application.
- No high-level payment/gift/story/broadcast domain model.
