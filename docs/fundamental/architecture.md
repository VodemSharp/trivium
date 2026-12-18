---
title: Architecture
last_reviewed: 2026-12-19
code_globs:
  - src/Trivium/**
  - src/Trivium.Generators/**
  - src/Trivium.Hosting/**
  - src/Trivium.RateLimiting/**
  - src/Trivium.AspNetCore/**
---

# Architecture

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Roadmap](../plan/roadmap.md) ·
[Deduplication](../reference/deduplication.md) · [Quality gates](quality.md) ·
[Telegram coverage](../reference/telegram-coverage.md) · [Diagnostics](../reference/diagnostics.md) ·
[Observability](../reference/observability.md) · [Resilience](../reference/resilience.md) ·
[Security](../reference/security.md)

## Goals

1. Turn one Telegram update into exactly one handler invocation with deterministic semantics.
2. Make handler registration compile-time checked and reflection-free.
3. Support polling and webhooks equally, including many bots in one process.
4. Keep persistence out of the framework: the core stores nothing, and schema, stores, migrations and conversation state
   belong to the application. Authorization belongs to the application too: the core ships guards, not roles or
   permissions.
5. Be AOT/trimming-safe, observable and testable from the first commit.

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
- `Trivium.Deduplication` may reference `Trivium.Hosting` and `Microsoft.Extensions.*`; no server client, no database
  driver.
- `Trivium.RateLimiting` may reference `Trivium.Hosting` and `Microsoft.Extensions.*`; no server client, no database
  driver.
- `Trivium.Hosting` may reference `Trivium` and `Microsoft.Extensions.*`; it knows the outbound limiter seam
  (`IOutboundRateLimiter`) but no Telegram-aware policy.
- `Trivium.AspNetCore` may reference `Trivium.Hosting` and ASP.NET Core; never `Trivium.Deduplication` or
  `Trivium.RateLimiting`.
- `Trivium.Generators` references Roslyn only; it must not reference `Microsoft.CodeAnalysis.Workspaces`.
- No project under `src` references Npgsql, Dapper, a database provider or a migration tool.
  Persistence is application code, and the samples show how to write it.
- These rules are enforced by architecture tests.

Ingress filters are core — the dispatcher runs them before routing — but a filter implementation is policy. Dedup ships
in `Trivium.Deduplication`; `Trivium` only knows `IUpdateIngressFilter` and the outcome a filter returns. The filter
contract also has no-op `CompleteAsync` and `AbandonAsync` hooks: the dispatcher completes a claim after a successful
dispatch and abandons it on failure or cancellation, and the webhook endpoint abandons it when the enqueue is rejected.
The hooks carry no dedup policy. A shared backend is application code implementing `IUpdateDeduplicator`. The key
layout, lease and window rules are in [Deduplication](../reference/deduplication.md).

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
                  │  Update ingress     │  validate bot, size, secret,
                  │  (IUpdateIngress)   │  run ingress filters, build envelope
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │  IUpdateDispatcher  │  create scope, resolve actor
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │    Route matcher    │  kind → exact → prefix → default
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │   Guard pipeline    │  global → group → route
                  │  IUpdateGuard       │  deny = stop, never fallback
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │    Middleware       │  before hooks (ordered)
                  │  IUpdateMiddleware  │  may short-circuit
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │   Generated invoker │  direct call, no reflection
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │    Middleware       │  after hooks (reverse order)
                  └──────────┬──────────┘
                             ▼
                  ┌─────────────────────┐
                  │  IUpdateErrorHandler│  log, classify, surface
                  └─────────────────────┘
```

Properties:

- **One scope per update.** Scoped services (application stores, user context) live and die with the update.
- **Dedup is transport-agnostic.** Polling, webhooks and in-process dispatch share `IUpdateIngressFilter`; the filter
  ships in `Trivium.Deduplication` and is enabled with `AddDeduplication()`, so it then runs on every transport. The
  polling offset remains the primary acknowledgement.
- **Every dispatch returns a verdict.** `DispatchResult.Dispatched` after the pipeline (including no match or a denied
  guard), `Acknowledged` when an ingress filter handled the update elsewhere, `Deferred` when it cannot run now, and
  `Failed` when the configured error handler handled a pipeline failure. Transports map the verdict to 200/409/500 or to
  offset advance/backoff.
- **One route per update.** Fan-out is not supported; compose multiple concerns inside the handler or through
  middleware.
- **No mutable global state.** The route table, registry and options are immutable after startup.
- **Cancellation everywhere.** Host shutdown and per-handler timeouts flow into the token. The webhook's request abort
  token does not: a transport timeout must not cancel work whose reply is sent through `ITelegramBotClient`.
- **Errors never escape the loop.** They are classified (`ApiRequestException`, `OperationCanceledException`,
  handler exception, data access exception) and handled by the configured error handler.

## Core types (indicative)

```csharp
public readonly record struct BotId(long Value);
public readonly record struct UserId(long Value);
public readonly record struct ChatId(long Value);
public readonly record struct MessageId(long Value);
public readonly record struct UpdateId(long Value);

public enum UpdateKind
{
    Unknown = 0,
    Message,
    EditedMessage,
    ChannelPost,
    EditedChannelPost,
    CallbackQuery,
    InlineQuery,
    ChosenInlineResult,
    ShippingQuery,
    PreCheckoutQuery,
    Poll,
    PollAnswer,
    ChatMember,
    MyChatMember,
    ChatJoinRequest,
    BusinessConnection,
    BusinessMessage,
    EditedBusinessMessage,
    DeletedBusinessMessages,
    MessageReaction,
    MessageReactionCount,
    ChatBoost,
    RemovedChatBoost,
    PurchasedPaidMedia,
    GuestMessage,
    ManagedBot,
    Subscription,
    StoppedMessageGeneration
}

public sealed class TriviumContext
{
    public TriviumContext(
        UpdateEnvelope envelope,
        ITelegramBotClient bot,
        IServiceProvider services,
        CancellationToken ct,
        RouteMatch? match = null,
        BotInfo? botInfo = null);

    public UpdateEnvelope Envelope { get; }
    public ITelegramBotClient Bot { get; }
    public IServiceProvider Services { get; }
    public CancellationToken CancellationToken { get; }
    public RouteMatch? Match { get; }
    public BotInfo? BotInfo { get; }
    public RouteParameters Parameters { get; }
    public CommandArguments Arguments { get; }
    public IDictionary<object, object?> Items { get; }

    public Task<Message> SendAsync(string text, CancellationToken ct);
    public Task<Message[]> SendHtmlAsync(string html, CancellationToken ct);
    public Task<Message> ReplyAsync(string text, CancellationToken ct);
    public Task<Message?> EditAsync(string text, CancellationToken ct);
    public Task<Message?> EditHtmlAsync(string html, CancellationToken ct);
    public Task DeleteAsync(CancellationToken ct);
    public Task AnswerCallbackAsync(string? text, bool showAlert, CancellationToken ct);
    public Task AnswerInlineAsync(IEnumerable<InlineQueryResult> results, CancellationToken ct);
    public Task<TGFile> DownloadFileAsync(FileBase file, Stream destination, long maxBytes, CancellationToken ct);
}
```

`TriviumContext` takes the resolved `UpdateEnvelope`, so the bot id, kind, actor and chat cannot contradict the update.
The envelope exposes what was resolved; the context adds what the pipeline provides — client, scope, token, items,
route, arguments and the current bot identity (`BotInfo`). It never renames envelope fields and never re-exposes payloads:
a handler receives the typed payload as a parameter, and middleware that needs a specific payload reads it from
`Envelope.Update`.
It is a sealed class, not a struct: it holds service references, a dictionary and is passed through async boundaries.
The helpers are deliberately minimal — they resolve the update's chat, message or query identifiers, validate that the
update supports the operation, and carry only the essential payload; every advanced Bot API option stays on `Bot`. A
helper whose update cannot support it throws `InvalidOperationException` before calling Telegram. Telegram API failures
are never swallowed: `ApiRequestException` propagates unchanged. The HTML helpers delegate parsing to Telegram.Bot's
`SendHtml`/`EditHtml` helpers, and `DownloadFileAsync` enforces its byte limit before and during the download. The Bot
API 8–10 helpers add ephemeral replies, reaction changes, Stars refunds, actor verification, suggested-post decisions,
live photos and chat join request query answers; they use the same validation and failure rules. The stateless
`WebAppInitDataValidator.Validate` checks Mini App `initData` with the Bot API HMAC scheme, a constant-time signature
comparison and an expiry check against `TimeProvider`, returning typed user, chat and session fields while retaining
the raw decoded fields. Value objects are used for identifiers so Telegram's many `long` values cannot be mixed
accidentally.

The context's `CancellationToken` is the token the dispatcher passes to guards, the error handler and the handler;
middleware reads it from the context, and the helpers take it explicitly so a handler can pass a narrower token for
its own calls.

## Handler model

### Attributes

```csharp
[MessageCommand("/start")]
[CommandDescription("Start the bot")]
public static ValueTask Start(TriviumContext ctx, CancellationToken ct)
{
    return ctx.ReplyAsync("Hello!", ct);
}

[CallbackQuery("menu:settings")]
public static ValueTask Settings(TriviumContext ctx, SettingsCallback data, CancellationToken ct)
{
    return ctx.EditAsync($"Theme: {data.Theme}", ct);
}

[CommandGroup("admin")]
public sealed class AdminCommands
{
    [MessageCommand("/grant")]
    [ModeratorOnly] // your guard: an attribute backed by IUpdateGuard
    public async ValueTask Grant(TriviumContext ctx, CommandArguments args, CancellationToken ct)
    {
        // ...
    }
}
```

`[ModeratorOnly]` is illustrative: Trivium ships no role model. The attribute is yours; it implements `IUpdateGuard`
and reads whatever principal your application already owns.

`[UpdateHandler]` without a kind is the catch-all; `[UpdateHandler(UpdateKind.X)]` targets one update kind. The
attribute hierarchy mirrors the route shapes: `UpdateHandlerAttribute` carries the kind and `TemplateHandlerAttribute`
adds `Text` and `IgnoreCase`; route attributes describe matching only. Command metadata is declared separately with
method-level attributes: `[CommandDescription("...")]` (repeatable; an optional `Language` marks a localized
description), `[CommandOrder(n)]`, `[CommandHidden]`, `[CommandScope(BotCommandScopeType.AllGroupChats)]` and
`[CommandEphemeral]`. They apply to the command routes on the method; attributes on a method without a command template
are ignored with `TRIVIUM0017`. Bot scoping comes from `[Bot("main")]`: a method-level `[Bot]` replaces the class-level
scope, a method without one inherits it, and neither means every bot. `[CommandGroup("admin")]` labels the group without
rewriting route text.

Class-level attributes compose onto every handler in the class: your guard attributes become guards, `[Bot]` scopes the
routes, and `[CommandGroup]` labels the group. Every class that declares handlers is marked
`[BotController]`; a controller with instance handlers is registered in the container with the lifetime
`[ControllerLifetime]` declares (scoped by default), while a controller with only static handlers is called directly.
Group middleware is registered explicitly (`AddGroup("admin").UseMiddleware<T>()`); there is no mutable runtime group
object.

Attributes are the only route-authoring model. There is no delegate-based registration call alongside them: one
authoring model means one signature validator, one diagnostic set, and no choice to explain. Host configuration stays
fluent — `AddBot`, `UsePolling` and `AddGroup(...).UseMiddleware<T>()` are builder calls, not route definitions.

### Route table contract

The generator emits the artifacts into the consuming assembly and, when `Trivium.Hosting` is referenced, one
composition root, `Trivium.Generated.TriviumApplication`. It implements the public
`Trivium.Hosting.ITriviumApplication` with static abstract members for the table, invoker, controller services, command
manifest and allowed-update set. The application registers it once:

```csharp
builder.Services.AddTrivium<Trivium.Generated.TriviumApplication>(trivium =>
{
    trivium.AddBot("main", bot => bot.UsePolling().WithToken("100:secret"));
});
```

`AddTrivium` builds the table and invoker once, validates every route has a handler and every `[Bot]` scope names a
configured bot, registers the generated controller services and stores the bot options as singletons. No scanning or
reflection is involved.

The artifacts are emitted only when the compilation references the kernel, and the application composition additionally
requires `Trivium.Hosting`, so a project that shares the generator package without the framework stays clean.

The table and its route descriptors are public because generated code lives in the user's assembly. A descriptor is
one of three shapes: a `TemplateRoute` that matches text — `MessageRoute`, `CallbackQueryRoute` and `InlineQueryRoute`
fix the kind, the separator and the options each kind supports — a `DefaultRoute` that answers a kind when no template
matches, or the single `FallbackRoute`. Invalid combinations are therefore not expressible: a fallback cannot carry
text and a route without text cannot claim `IgnoreCase`.

They are data: an exact-match dictionary, a sorted prefix array, the callback dictionary, the defaults and the per-bot
scopes. Every descriptor carries an optional name, tags and the bot names it serves (empty means every bot). The matcher
only considers routes whose scope contains the current bot, and validation treats routes as conflicting only when their
scopes overlap. They are the compilation target, not a second way to write handlers, and `Trivium.Testing` populates the
same types so tests can dispatch a small table without a generator. A missing or mismatched table fails at startup.

Dispatch is direct call sites: no `Delegate`, no `DynamicInvoke` and no runtime type inspection anywhere in routing or
dispatch.

### Supported signatures

| Parameter                                     | Allowed          | Notes                       |
| --------------------------------------------- | ---------------- | --------------------------- |
| `TriviumContext`                              | Yes, at most one | Optional                    |
| Typed payload (`Message`, `CallbackQuery`, …) | Yes, at most one | Must match the update kind  |
| `CancellationToken`                           | Yes, at most one | From transport and shutdown |
| `CommandArguments`                            | Yes, at most one | Parsed text tail            |
| `[CallbackData]` payload                      | Yes, at most one | Callback routes only        |
| Anything else                                 | No               | Compile-time diagnostic     |

A second parameter in the same slot is a diagnostic (`TRIVIUM0005`; `TRIVIUM0012` for a second `CancellationToken`).

The typed parameter is the update's primary payload; related objects come from the context, for example
`ctx.CallbackQuery.Message` for the message a callback was attached to.

Return types follow the same closed-list rule:

| Return                | Allowed                     |
| --------------------- | --------------------------- |
| `Task`                | Yes                         |
| `Task<T>`             | Yes (result ignored/logged) |
| `ValueTask`           | Yes                         |
| `ValueTask<T>`        | Yes                         |
| `void` / `async void` | No                          |

Services are injected through the handler class constructor (instance handlers) or resolved from
`ctx.Services` (static handlers).

## Source generator

### Inputs

- Methods/classes annotated with update attributes.
- `[CommandGroup]`, `[Bot]`, `[BotController]`, `[ControllerLifetime]` and user-defined guard attributes.
- `[CallbackData]` partial types.

There is no partial-class hook for hand-written registrations: the attribute set is the complete input.

### Outputs

| Generated file                       | Contents                                                                   |
| ------------------------------------ | -------------------------------------------------------------------------- |
| `TriviumApplication.g.cs`            | Composition root implementing `ITriviumApplication` (hosting only)         |
| `TriviumRouteTable.g.cs`             | Provider that builds the route table from the declared routes and defaults |
| `TriviumHandlerInvoker.g.cs`         | Direct calls to static methods / resolved instance handlers                |
| `TriviumServiceMap.g.cs`             | DI registrations with chosen lifetimes                                     |
| `TriviumCommandManifest.g.cs`        | Per-bot manifest for `SetMyCommands` (metadata and translations)           |
| `TriviumCallbackDataSerializer.g.cs` | Compact encode/decode with `System.Text.Json`, no reflection               |
| `TriviumAllowedUpdateSet.g.cs`       | Per-bot minimal `AllowedUpdates` set from routed kinds                     |
| `TriviumStartupValidator.g.cs`       | Startup checks that cannot be expressed as diagnostics                     |

File names and boundaries in this table are indicative; the exact generated surface is settled by tests in M2.
Generated type names are singular and describe the artifact they own (`TriviumRouteTable`, `TriviumServiceMap`,
`TriviumCommandManifest`), never plural container classes (`TriviumRoutes`, `TriviumServices`, `TriviumCommands`).

### Mirrored rules

The generator cannot reference the kernel: it is a `netstandard2.0` compiler extension, and the compiler loads it in
hosts that also run on .NET Framework. Rules it must reach at build time are therefore mirrored inside
`Trivium.Generators` — route-template parsing, overlap and the canonical key today, `UpdateKind` and payload names
alongside them. A mirrored rule is trusted only when a parity test runs the same cases through the kernel's own
constructors and table; `RouteTemplateTests` and `MetadataTests` are those oracles. Mirroring a rule without one is a
bug.

### Diagnostics

Diagnostics are documented in [the diagnostics reference](../reference/diagnostics.md) and kept in step with the
generator as each rule lands. IDs and severities are provisional until the implementation exists and are reviewed
before M2 exits. A build with an ambiguous or duplicate route must fail; warnings are only for quality issues such as
a missing description or a constant callback payload that may exceed the size limit. House-style analyzers are
described in [in-house analyzers](quality.md#In-house%20analyzers).

### Why a generator

- Direct calls: no `MethodInfo.Invoke`, no `TargetInvocationException`, no sync-over-async.
- Build-time validation: duplicate/ambiguous routes cannot ship.
- AOT/trimming: no runtime discovery.
- Command manifest and `AllowedUpdates` are derived from the same source of truth as routing.
- IDE navigation: attributes are normal code; generated code is navigable and deterministic.

## Routing rules

These rules are the contract; the tests follow them.

| Step | Rule                                                                                                                                                                                                                              |
| ---- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Update kind must match the route's kind.                                                                                                                                                                                          |
| 2    | An exact template match — every segment compared, nothing captured — wins over any template that captures or leaves arguments.                                                                                                    |
| 3    | A template is a segment list: whitespace-separated for message and inline routes, `:`-separated for callback routes. Each segment is literal text or one `{name}` capture, and a capture occupies a whole segment.                |
| 4    | Among templates that still match, the most specific wins: more literal segments, then more literal characters, then more segments. Equal specificity is a startup error.                                                          |
| 5    | A message template matches a prefix of the segments and the rest becomes arguments; a callback template must consume every segment. The default route runs only when no template matches, and the fallback then catches any kind. |
| 6    | Multiple defaults for the same kind and bot are startup errors.                                                                                                                                                                   |
| 7    | `/start@MyBot` matches `/start` when the mention is this bot's username; other mentions do not match.                                                                                                                             |
| 8    | Text comparison is ordinal and case-sensitive by default; `IgnoreCase` is per route.                                                                                                                                              |
| 9    | Only the message text is matched; captions and other media fields are payload.                                                                                                                                                    |
| 10   | A failed guard stops the update. It never falls through to another route, default or unfiltered list.                                                                                                                             |
| 11   | Exactly one route runs per update. Fan-out is not supported; compose concerns inside the handler.                                                                                                                                 |
| 12   | No match is acknowledged rather than thrown; unknown update kinds are logged and handed to the catch-all when one is configured.                                                                                                  |

Arguments:

```text
Route:   /move {direction} {steps}
Update:  /move@MyBot   north 3 now
Match:   template (mention normalized)
Params:  direction = north, steps = 3
Args:    "now"   (trimmed remainder)
```

The captures land in `RouteParameters` (addressable by the names written in the template) and the remainder lands in
`CommandArguments`, which exposes `Raw`, `Values` (quote-aware), `TryGet<T>` and `IsEmpty`. Neither throws on malformed
input: `TryGet` returns `false` and the parser treats an unbalanced quote as running to the end of the tail.

The matcher's no-match path is allocation-free: `RouteMatcherAllocationTests` measures zero bytes per lookup for an empty
table, unscoped routes, parameterized templates and routes scoped to another bot. Candidate enumeration uses indexed
loops, scope checks avoid LINQ closures, and captures are allocated only after a template fully matches.

## Guards and middleware

### Guards

`IUpdateGuard` answers allow/deny for a route. Guards are resolved from the update scope and evaluated in a documented
order:

```csharp
public interface IUpdateGuard
{
    ValueTask<GuardResult> EvaluateAsync(TriviumContext ctx, CancellationToken ct);
}

public readonly record struct GuardResult(bool IsAllowed, string? Reason)
{
    public static GuardResult Allow { get; } = new(true, null);
    public static GuardResult Deny(string reason) => new(false, reason);
}
```

1. global guards (registered on `TriviumBuilder`);
2. group guards (`[CommandGroup]` / group builder);
3. route guards (attributes on the handler).

Guards are user code: custom `IUpdateGuard` implementations and guard attributes registered by the user. Trivium ships no
guard that reads a database; a state gate is an ordinary guard in your application.

A guard receives an `TriviumContext` and a read-only `RouteInfo`. It must not mutate the context. Denial returns
`GuardResult.Deny(reason)`; the dispatcher applies the configured denied behavior:

| Behavior           | Effect                                |
| ------------------ | ------------------------------------- |
| `Ignore` (default) | Stop silently, log at debug/info.     |
| `Reply`            | Send a configured message, then stop. |
| `Custom`           | Invoke an `IDeniedUpdateHandler`.     |

No denial behavior falls through to another route.

### Authorization is application-defined

Trivium evaluates guards; it ships no role or permission model. Read your own principal from whatever store you
already have, decide, and return `GuardResult.Deny(reason)`. Register a custom `IUpdateGuard` globally, per group or as
a route attribute. Trivium guarantees evaluation order, immunity from middleware ordering, and that a denial stops the
route.

### Why guards are not ordinary middleware

A guard is a declarative predicate attached to a route (or globally/group-scoped) that answers one question: may this
route run? The dispatcher evaluates the guards for the selected route before the middleware pipeline, so a denial has
one tested meaning and cannot "continue" by forgetting to call `next`.

Middleware is imperative and composable: it observes, mutates, wraps before/after behavior and may short-circuit.
Internally both share invocation plumbing, but guards are not registered as user middleware and do not participate in
middleware ordering. If a deny were ordinary middleware, every implementation could accidentally call `next` after a
denial, and the route table could no longer describe which routes are protected.

### Middleware

`IUpdateMiddleware` wraps the handler:

```csharp
public interface IUpdateMiddleware
{
    ValueTask InvokeAsync(TriviumContext ctx, UpdatePipeline pipeline);
}
```

Typical uses: user tracking, timing/metrics, transaction boundaries, state snapshot loading. Middleware order is
explicit: global → group → route, and after-hooks run in reverse. Middleware may short-circuit by not calling `pipeline`.

Before/after "actions" from the old library are middleware, not a separate concept. This removes the ordering ambiguity
and the group composition bugs.

## Multi-bot

```csharp
builder.Services.AddTrivium<Trivium.Generated.TriviumApplication>(trivium =>
{
    trivium.AddBot("support", bot => bot
        .UsePolling()
        .WithToken("100:secret")
        .WithUsername("support_bot")
        .UseRoutes<SupportRoutes>());

    trivium.AddBot("shop", bot => bot
        .UseWebhook(options => options.Secret = "shop-telegram-secret")
        .WithToken("200:secret")
        .WithUsername("shop_bot")
        .UseRoutes<ShopRoutes>());
});
```

Bot registration stays fluent. Applications that load bot definitions from configuration read the section themselves and
call `AddBot` in a loop; Trivium does not ship a configuration schema, because the section shape, the secret source and
the transport defaults are application policy. Validation is source-agnostic: `AddTrivium` rejects empty or duplicate
names, missing or malformed tokens, duplicate token ids, missing transports, routes without handlers and route scopes
naming an unconfigured bot.

Design:

- `IBotRegistry` is immutable after startup; it copies its input into a read-only collection and `BotDescriptor` carries
  the name, the `BotId` derived from the token prefix, the transport, the canonical `Username` and any
  `UsernameAliases`. Explicit usernames come from `WithUsername` and `WithUsernameAlias`; at host startup every enabled
  bot without one resolves its canonical username with `GetMe` before the transports start, and the dispatchers are
  materialized afterwards. Adding/removing bots requires a restart; there is no hot reload in 1.0.
- Renaming a bot: set the new canonical username and keep the old one as an alias for the migration window, then remove
  the alias promptly. The old username is released on rename and another bot can claim it, so an alias is a temporary
  aid, not permanent configuration.
- `ITelegramBotClient` and `IUpdateDispatcher` are registered as keyed singletons per enabled bot; `AddTrivium` resolves
  guards, middleware and the ingress from DI and registers `LoggingUpdateErrorHandler` as the default error handler.
  `TriviumContext.BotInfo` exposes the current bot's name, id, canonical username and aliases to handlers. Each update
  scope also exposes `IBotContextAccessor`; the dispatcher sets it before guards run, so handlers and scoped services can
  partition their data by `BotId` without ambient state.
- Routes are global by default; `[Bot("name")]` or `UseRoutes<T>()` narrows them. The startup route inventory logs the
  effective matrix.
- Application storage includes `bot_id`; every query is scoped to one bot and cannot accidentally read across bots.
- Transports are independent: one bot can poll while another uses a webhook.
- `IBotLifecycle` starts, stops and restarts one bot's transport by name while the host keeps running. Each polling
  service is restartable and stopping one bot drains only its own in-flight update; bots without a managed polling
  transport reject the call with a configuration error.
- No ambient static current-bot state; `TriviumContext.Envelope.BotId`, `TriviumContext.BotInfo` and
  `IBotContextAccessor` are authoritative.

## Hosting

- `StartupBannerService` runs first and logs the hosting assembly version, the bot count, each bot's transport and the
  route count. It never reads a token.
- Per-update logs are scoped with `BotId`, `BotName`, `UpdateId`, `UpdateKind` and `Route`. `AddTrivium` installs the
  scope middleware as the outermost stage, and `LoggingUpdateErrorHandler` opens the same scope for failures.
- `Unknown` updates are logged at warning level with the same scope before they reach the dispatcher, then routed to the
  catch-all when one exists; without a catch-all they are acknowledged and dropped, never thrown.

### Polling (`Trivium.Hosting`)

```csharp
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddTrivium<Trivium.Generated.TriviumApplication>(
    a => a.AddBot("main", b => b.UsePolling().WithToken("100:secret")));
builder.Services.AddTriviumHealthChecks();
var host = builder.Build();
await host.RunAsync();
```

- One restartable `BotPollingService` (an `IHostedService`) per polling bot; the identity service is registered first,
  so `GetMe` and dispatcher materialization finish before the first `GetUpdates`. A transient polling failure in one
  bot's loop does not stop another; a fatal receiver fault requests host shutdown because the bot cannot recover until
  the process restarts.
- `ReceiveAsync` with the full `IUpdateHandler` error handler; `ReceiverOptions.AllowedUpdates` is the generated per-bot
  set. Updates are dispatched sequentially through the keyed dispatcher, so `GetUpdates` pauses while an update is in
  flight and nothing buffers without bound.
- Every polling error retries forever: exponential from 1 s to 60 s with up to 20% jitter; 429 honours `retry_after`;
  401 and 409 hold at the 60 s cap and log actionable guidance (invalid token, or another poller). Only host
  cancellation or a fatal receiver error stops the loop.
- A fatal receiver error stops the loop, marks the bot as stopped and requests host shutdown through
  `IHostApplicationLifetime.StopApplication`; the library never calls `Environment.Exit`.
- The offset belongs to Telegram and is not persisted. Optional dedup runs through the shared ingress filter; without
  it polling is at-least-once. The receiver owns the offset: `Dispatched`, `Acknowledged` and `Failed` advance it, while
  `Deferred` holds it at the deferred update, backs off and re-reads the batch. A `Failed` handler is logged and the
  offset advances; polling does not retry that update.
- Shutdown stops intake, waits for the in-flight update to finish for up to `HostOptions.ShutdownTimeout`, then cancels
  its handler token. A handler that ignores cancellation is logged; the host's shutdown timeout force-stops the process.
- A configurable polling in-flight budget is a later slice; webhook health reporting lives in the hosting health checks.

### Webhooks (`Trivium.AspNetCore`)

```csharp
builder.Services.AddTrivium<Trivium.Generated.TriviumApplication>(a =>
    a.AddBot("main", b => b
        .UseWebhook(options =>
        {
            options.Secret = "a-telegram-secret";
        })
        .WithToken("100:secret")));

builder.Services.AddTriviumWebhook();

app.MapTriviumWebhook(); // POST /trivium/bots/{botId}/updates
```

- The endpoint resolves the numeric `{botId}` through `IBotRegistry`; an unknown bot, a non-webhook bot or a missing id is
  a 404 with no registry detail.
- `WebhookOptions.Secret` is required. The header is compared with `CryptographicOperations.FixedTimeEquals`; a missing
  or empty header is 401, a mismatch is 403, and the provided value is never logged. Startup fails when a webhook bot has
  no secret.
- Secret rotation is opt-in: set `WebhookOptions.PreviousSecret` and `PreviousSecretExpiresAt`; the previous secret is
  accepted with the same constant-time comparison until the explicit deadline, and each acceptance is logged without the
  secret. Both properties are required together; leave them unset to disable rotation. The current secret always wins.
- `WebhookOptions.AllowedNetworks` is an optional defense-in-depth allowlist of `IPNetwork` ranges. An empty list accepts
  every remote address; otherwise an address outside every network is 403 after the secret check. The allowlist never
  replaces the secret, and IPv4-mapped addresses are normalized to IPv4 before matching. The remote address is the direct
  connection endpoint, so a proxy deployment configures `ForwardedHeadersMiddleware` with trusted proxies or networks.
- The body must be `application/json`; the default limit is 1 MiB (`WebhookOptions.MaxBodySizeBytes`); a larger body is
  413, and a stricter Kestrel or per-bot limit is never raised. `WebhookOptions.MaxJsonDepth` (default 64, valid 1-1024)
  rejects deeper JSON with 400 before dispatch. Malformed JSON is 400 with no payload echo.
- Opt-in webhook management (`UseWebhookManagement`) calls `SetWebhook` at startup with the configured URL, the same
  secret, the application's allowed updates, and the optional `DropPendingUpdates`, `MaxConnections`, IP address and
  certificate. An existing webhook is left untouched unless `Replace` is set; one that already points to the configured
  URL is treated as managed, so `DeleteOnShutdown` removes it, while a different URL is never deleted. The URL must be
  HTTPS except for a loopback URL in Development.
- `AckMode.AfterProcess` (default) dispatches inline and returns 200 after the pipeline. A failure reported to the error
  handler returns `DispatchResult.Failed` and the endpoint returns 500, so Telegram retries; a crash before the 200 also
  makes Telegram retry. An optional `ConcurrencyLimit` returns 503 when the bot is saturated, and `HandlerTimeout` links
  the handler token to host shutdown and cancels it after the timeout, returning 500. Handlers must therefore be
  idempotent.
- `AckMode.AfterEnqueue` runs the ingress filters in the request path, enqueues into a bounded channel (`QueueCapacity`,
  default 1000) and returns 200 before processing. A full queue returns 503, which Telegram retries, but accepted updates
  are at-most-once: the queue is in memory, so a crash loses them and Telegram does not retry. A shutdown drain that
  exceeds the host timeout also loses the remainder. The same `HandlerTimeout` bounds each queued handler; a timeout is
  logged and the update is dropped. Use it only for loss-tolerant, idempotent work; a durable outbox is application code.
- Register the queue and the optional concurrency gate with `AddTriviumWebhook()` before mapping the endpoint; the
  background dispatcher drains the queue with graceful shutdown. Deduplication (M5) reduces duplicates; it does not make
  the queue durable. Register it with `services.AddDeduplication()`: the filter claims the update before the endpoint
  returns 200, the dispatcher completes the claim after dispatch, and a rejected enqueue releases it.
- `RetryAfterSeconds` (default 1) sets the advisory `Retry-After` header on 409, 500 and 503; 0 omits it. Telegram
  retries non-2xx on its own schedule.
- The update is deserialized with Telegram.Bot's source-generated `JsonBotSerializerContext`; no Newtonsoft.
- Dispatch uses host shutdown and the optional handler timeout, not `RequestAborted`; `Dispatched` and `Acknowledged`
  return 200, `Deferred` returns 409, `Failed` and a timeout return 500, and a saturated concurrency limit returns 503.
- The logged remote IP is the direct connection endpoint. Behind a reverse proxy, the host must enable
  `ForwardedHeadersMiddleware` with trusted proxies or networks; Trivium never parses forwarding headers itself.

### Command synchronization (`Trivium.Hosting`)

```csharp
builder.Services.AddTrivium<Trivium.Generated.TriviumApplication>(
    a => a.AddBot("main", b => b
        .UsePolling()
        .WithToken("100:secret")
        .WithCommandSync(CommandSyncMode.Replace)
        .WithCommandLanguages("de", "fr")));
```

- Opt-in per bot with `WithCommandSync`; `CommandSyncMode.None` is the default so startup never overwrites manual
  configuration. `WithCommandLanguages` adds languages without explicit description entries, such as those resolved by
  `ICommandDescriptionLocalizer`; languages declared by `[CommandDescription(..., Language = "de")]` are synchronized
  automatically.
- `MissingOnly` appends commands from the manifest that the scope does not have and leaves existing commands untouched.
  `Replace` sets exactly the generated manifest and deletes manual commands; an empty manifest deletes the scope's
  commands.
- Scopes use Telegram's `BotCommandScope`: default, all private chats, all group chats, all chat administrators, a
  specific chat, its administrators, or a chat member. A manifest entry without `[CommandScope]` joins every configured
  scope; `[CommandScope(BotCommandScopeType.X)]` narrows it to configured scopes whose `.Type` is `X`. Specific chat or
  member identifiers come from those configured scopes at runtime.
- The generator emits `CommandManifestEntry` items with command, description, scope, language, hidden and ephemeral
  flags. `[CommandDescription]` declares the default and localized descriptions; `[CommandHidden]` keeps an entry out
  of `SetMyCommands`, and `[CommandEphemeral]` sets `BotCommand.IsEphemeral`. Hidden entries are never sent.
- An optional `ICommandDescriptionLocalizer` registered in DI resolves a description for `(command, language)` during
  sync. Returning `null` or whitespace falls back to the declared description for that language, then the default
  description. The framework has no resx or `ResourceManager` dependency; applications choose their own storage.
- Command names are normalized the same way as routing: whitespace is collapsed for template matching and
  `/command@bot` mentions are stripped before matching, while the generated manifest advertises the bare command name.
- The identity service runs first; command sync runs next, before polling starts, and applies to polling and webhook bots
  alike. One failing scope or language logs a warning and does not stop the bot or the other scopes and languages.
- The sync is idempotent per scope and language: `GetMyCommands` is compared with the desired list (including the
  ephemeral flag) and `SetMyCommands` is skipped when nothing changed.

### Health checks (`Trivium.Hosting`)

```csharp
builder.Services.AddTriviumHealthChecks();

app.MapTriviumHealth(); // GET /health, JSON with per-check data
```

- Opt-in `AddTriviumHealthChecks()` registers three checks under the `trivium` and `ready` tags:
  `trivium-bot-registry`, `trivium-bot-transports` and `trivium-bot-webhooks`.
- The registry check reports the configured bots and each bot's transport. The transport check reports every polling
  bot as healthy while its loop runs, degraded while it has consecutive polling failures, and unhealthy when it is not
  running. Webhook and disabled bots are listed as unmonitored by the transport check.
- The webhook check calls `GetWebhookInfo` for every bot with managed webhooks: a missing registration or a delivery
  error degrades the result, a failed query makes it unhealthy, and the data carries the last error date and message
  without the secret or the webhook URL.
- `BotHealthTracker` records the polling loop state, the last successful update, the last failure and the consecutive
  failure count. The recorded failure description is a sanitized classification (`ApiRequestException 500`,
  `HttpRequestException`), never the raw transport message or a token.
- The checks expose per-bot state in their `HealthCheckResult.Data`; `Trivium.AspNetCore.MapTriviumHealth` maps a
  JSON endpoint that renders the report status, duration and every check's data, including the per-bot webhook status.
  The host still owns the route and can replace the writer with its own `MapHealthChecks` options.
- Outbound rate limiting uses the `IOutboundRateLimiter` seam in `Trivium.Hosting` with the Telegram-aware
  implementation in `Trivium.RateLimiting`; Telegram.Bot retry configuration and the polling circuit breaker (after three
  consecutive 401/403/409 failures) live in `Trivium.Hosting`. See [Resilience](../reference/resilience.md).

## Persistence boundary

```text
Trivium               IUpdateIngressFilter, IngressOutcome; no data access, no schema, no state
Trivium.Deduplication dedup filter and in-memory deduplicator: ephemeral coordination state
Trivium.RateLimiting  outbound limiter windows: ephemeral coordination state
Trivium.Hosting       registers ingress filters and the outbound limiter seam
Application           schema, migrations, stores, conversation state, shared dedup and rate limiting backends
```

- The framework never opens a database connection. There is no schema, no store package and no migration tool in the
  distribution.
- Dedup is coordination, not storage: it holds a bounded set of in-flight and recently handled update ids, and a shared
  backend implements the same contract in application code.
- Conversation state is application code: a store, a schema and a guard. `samples/Trivium.Sample.Postgres` is the
  reference; shared dedup and outbound rate limiting backends are a separate sample, `samples/Trivium.Sample.Redis`.
- Guards keep the seam honest: a state gate is an `IUpdateGuard`, so the framework never needs to know what a flow is.
- Filter semantics and the dedup key layout: [Deduplication](../reference/deduplication.md).

## Error handling

```csharp
public interface IUpdateErrorHandler
{
    ValueTask HandleAsync(TriviumContext ctx, Exception exception, CancellationToken ct);
}
```

Classification:

| Exception                                        | Treatment                                                                          |
| ------------------------------------------------ | ---------------------------------------------------------------------------------- |
| `OperationCanceledException` (host/update token) | Not an error; log at debug; do not retry.                                          |
| `ApiRequestException` (Telegram)                 | Log status/description, never the token; surface retry-after where available.      |
| `GuardDeniedException`                           | Handled by the denial policy, not the error handler.                               |
| `CallbackDataDecodeException`                    | Invokes the table's fallback route when one exists; otherwise reported.            |
| Application data access exception                | Application policy: retry idempotent reads; writes rely on upserts.                |
| Handler exception                                | Log with route/handler/bot/update; return 5xx in webhook mode if not acknowledged. |
| Unknown exception                                | Log with full exception; never crash the loop.                                     |

`Trivium.Hosting` ships `LoggingUpdateErrorHandler`, which logs the bot, update, matched route and exception through a
source-generated `LoggerMessage`; `AddTrivium` registers it through `TryAddSingleton`, so an application handler wins.

No `async void`. No fire-and-forget without an explicit supervisor and error path.

## Observability

- `ActivitySource "Trivium"` with one `trivium.update.dispatch` activity per update and child activities for webhook requests,
  handlers, deduplication and Telegram API calls. Application persistence is not instrumented by core; applications add
  their own `ActivitySource`/`Meter`.
- `Meter "Trivium"` with counters/histograms/gauges for received, processed, failed, dispatch/handler duration, Telegram
  request status/duration, dedup hits/misses and queue depth.
- Tags are bounded: bot id/name, update id/kind, route name, handler name, outcome, transport and Telegram
  method/status. Never chat id, user id, message text or callback data as metric labels.
- Logs use `LoggerMessage` and scopes: `BotId`, `BotName`, `UpdateId`, `UpdateKind`, `Route`.
- Redaction is enforced by tests: message text, captions, tokens, callback payloads, file URLs and phone numbers never
  appear in logs or telemetry.
- `Trivium.OpenTelemetry` registers instrumentation via `WithTriviumInstrumentation()`; exporters are the host's choice.
  The complete activity, metric and label reference is [Observability](../reference/observability.md).

## AOT and trimming

- No reflection in dispatch, routing, callback codecs or DI registration.
- `System.Text.Json` source-gen for every Trivium-owned payload (callback data, webhook update envelope where needed).
- No `dynamic`, no runtime expression compilation.
- `IsAotCompatible=true`, `IsTrimmable=true`, trim analyzers on.
- DI uses explicit registrations generated at compile time where possible; keyed services are supported.
- Native AOT publish validation is deferred beyond 1.0, but the architecture must not require reflection.

## Security model

- **Webhook:** secret token required in production; constant-time comparison and bounded rotation; optional IP allowlist
  as defense-in-depth; body and JSON depth limits; no payload echo in errors.
- **Tokens:** configuration/user-secrets only; never logged, traced, returned by health or included in exceptions.
- **Callback data:** untrusted; versioned, size-limited, typed decoding; malformed data is a handled failure.
- **SQL:** the framework issues none; application SQL is parameterized and runs under a least-privilege role.
- **PII:** store only what is needed; document retention; redact logs/metrics by default. The policy and checklist
  sign-off are in [Security](../reference/security.md).
- **Mini Apps:** `WebAppInitDataValidator.Validate` validates `initData` with HMAC, constant-time comparison and expiry
  (M7).
- **Dependencies:** scanning and update cadence in CI.

## Versioning and compatibility

- There is no public release before 1.0. The public API is frozen at 1.0 and follows SemVer afterwards.
- The public API snapshot is reviewed at every milestone; changes before 1.0 are allowed but intentional.
- `[Obsolete]` APIs get at least one minor release of notice and an analyzer warning after 1.0.
- Generated code is not part of the public API contract; only the attributes and runtime types are.

## Deliberate simplifications

These are choices, not omissions:

- One handler per update. Fan-out is not supported; compose handlers explicitly when one update has multiple concerns.
- No runtime plugin loading or assembly scanning at startup beyond the generated registration.
- No built-in queue/outbox in 1.0.
- No database layer: schema, migrations, stores and conversation state belong to the application.
- No high-level payment/gift/story domain model.
