---
title: Project structure
last_reviewed: 2026-12-24
code_globs:
  - src/**
  - tests/**
  - samples/**
---

# Project structure

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Architecture](architecture.md) · [Quality gates](quality.md) · [Packages](../reference/packages.md) ·
[Docs index](../README.md)

Folders become namespaces, and namespaces are public API. A consumer does not think "I need a model"; they think "I
need to handle an update". So a folder answers **which part of the framework owns this type**, not "what kind of
declaration is it". Folder names that describe a shape — `Models/`, `Services/`, `Internal/`, `Shared/`, `Common/` —
have no boundary, so they absorb anything that fits the shape and end up as a misc bucket.

## Rules

1. **A namespace names a concept**, not a declaration kind: `Trivium.Updates`, `Trivium.Routing`, `Trivium.Dispatch`.
2. **Two shared families keep their own folder**, because their members describe the same thing rather than one
   workflow: `Trivium.Identifiers` (every typed identifier, including `RouteId` although only routing consumes it) and
   `Trivium.Exceptions` (the error hierarchy).
3. **No root folder for a declaration kind.** Enums, extension classes, attributes, delegates and interfaces live with
   the concept they serve: `UpdateKind` and `UpdateKindExtensions` with the update model, `IUpdateGuard` with dispatch.
   An extension class sits next to the type it extends. A concept may group one of its roles into `<Concept>/<Role>/`
   with namespace `<Concept>.<Role>` when the group is large, homogeneous and meaningful only inside that concept —
   `Routing/Attributes/` is the case today. The subfolder holds only members of its parent concept; a type that belongs
   to another concept gets that concept's folder. Root-level `Attributes/`, `Models/`, `Services/`, `Internal/`,
   `Shared/` and `Common/` stay forbidden.
4. **A concept folder owns one model and its construction**, not the pipeline that consumes it. `UpdateResolver` builds
   the envelope, so it lives with the update model; the dispatcher that calls it does not.
5. **Visibility is not a role.** A public or internal type lives in the folder for its concept; the `internal` modifier
   hides it from the contract, not from the folder. The public API snapshot records only `public` types.
6. **The namespace mirrors the folder** (`IDE0130`). The namespace root is the package: `Trivium` for the kernel,
   `Trivium.Hosting`, `Trivium.AspNetCore`, `Trivium.Deduplication`, `Trivium.RateLimiting`, `Trivium.OpenTelemetry`,
   `Trivium.Testing`.
7. **One public type per file**, named after the type; file-scoped namespaces.
8. **Folders are not created speculatively.** A concept folder appears with its first type; empty folders are not
   committed.
9. **The namespace root holds entry points only.** A type belongs at the root when user code constructs, derives from
   or calls it directly; `TriviumContext` lives there, `UpdateEnvelope` does not — the dispatcher builds it. Result
   enums and other supporting types live with the concept they serve: `ChatJoinRequestQueryResult` sits in `Updates/`
   because it belongs to `ChatJoinRequest` handling. Everything else that describes or supports an entry point lives in
   its concept folder, and the root stays small.

## Layout

### `src/Trivium` (namespace root `Trivium`)

| Folder                | Owns                                                    | Current examples                                                                                                                                                                                                                                                 |
| --------------------- | ------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| root                  | Entry points only                                       | `TriviumContext`                                                                                                                                                                                                                                                 |
| `Updates/`            | Resolved update model, kinds and construction           | `UpdateEnvelope`, `Actor`, `UserActor`, `ChatActor`, `UpdateKind`, `UpdateKindExtensions`, `UpdateResolver`, `UpdateSource`, `ChatJoinRequestQueryResult`                                                                                                        |
| `Bots/`               | Bot identity carried by an update                       | `BotInfo`, `IBotContextAccessor`, `BotContextAccessor`                                                                                                                                                                                                           |
| `Routing/`            | Route shapes, matching, route table and command parsing | `Route`, `TemplateRoute`, `MessageRoute`, `CallbackQueryRoute`, `WidgetQueryRoute`, `SharedWidgetQueryRoute`, `InlineQueryRoute`, `DefaultRoute`, `FallbackRoute`, `RouteMatch`, `RouteMatcher`, `TriviumRouteTable`, `CommandArguments`, `CommandManifestEntry` |
| `Routing/Attributes/` | Compile-time authoring vocabulary for routes            | `[UpdateHandler]`, `[MessageCommand]`, conventions for every update kind, `[Bot]`, `[BotController]`, `[ControllerLifetime]`, command metadata attributes                                                                                                        |
| `Dispatch/`           | Guards, middleware, invoker, ingress, error handling    | `IUpdateDispatcher`, `TriviumDispatcher`, `DispatchResult`, `IUpdateGuard`, `GuardResult`, `IUpdateMiddleware`, `UpdatePipeline`, `IUpdateIngress`, `IUpdateIngressFilter`, `IngressOutcome`, `IUpdateErrorHandler`                                              |
| `Identifiers/`        | Typed identifier value objects                          | `BotId`, `UserId`, `ChatId`, `MessageId`, `UpdateId`, `RouteId`                                                                                                                                                                                                  |
| `Exceptions/`         | Exception hierarchy                                     | `TriviumException`, `MalformedUpdateException`, `TriviumConfigurationException`, `TriviumRoutingException`, `TriviumGuardException`, `TriviumInvocationException`, `TriviumRateLimitException`                                                                   |
| `WebApps/`            | Mini App `initData` validation                          | `WebAppInitData`, `WebAppInitDataValidator`                                                                                                                                                                                                                      |
| `Telemetry/`          | Activity source, meter and instrumentation helpers      | `TriviumTelemetry`, `UpdateOutcome`, `DeduplicationOutcome`, `ClientRequestStatus`                                                                                                                                                                               |

### `src/Trivium.Hosting` (namespace root `Trivium.Hosting`)

Root entry points: `TriviumServiceCollectionExtensions` (`AddTrivium`), `ITriviumApplication`.

| Folder           | Owns                                                               | Examples                                                                                                                                                                         |
| ---------------- | ------------------------------------------------------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Configuration/` | Builders, options and transport enums                              | `TriviumBuilder`, `BotBuilder`, `TriviumOptions`, `BotOptions`, `BotTransport`, `WebhookOptions`, `WebhookManagementOptions`, `AckMode`, `CommandSyncMode`, `CommandSyncOptions` |
| `Bots/`          | Immutable registry, identity resolution and lifecycle              | `IBotRegistry`, `BotDescriptor`, `BotIdentityService`, `IBotLifecycle`, `BotLifecycle`                                                                                           |
| `Polling/`       | Polling worker and retry policy                                    | `BotPollingService`, `PollingRetryPolicy`                                                                                                                                        |
| `Commands/`      | Command sync and optional localizer                                | `BotCommandSyncService`, `ICommandDescriptionLocalizer`                                                                                                                          |
| `Webhooks/`      | Webhook management                                                 | `BotWebhookManagementService`                                                                                                                                                    |
| `Health/`        | Health tracker and checks                                          | `BotHealthTracker`, `BotRegistryHealthCheck`, `BotTransportHealthCheck`, `BotWebhookHealthCheck`, `TriviumHealthCheckExtensions`                                                 |
| `Logging/`       | Error handler, update log scope, log dispatcher and startup banner | `LoggingUpdateErrorHandler`, `UpdateLogScope`, `UpdateLogScopeMiddleware`, `LoggingUpdateDispatcher`, `StartupBannerService`                                                     |
| `RateLimiting/`  | Outbound limiter seam and client decorator                         | `IOutboundRateLimiter`, `OutboundRequest`, `OutboundRateLimitResult`, `RateLimitedTelegramBotClient`                                                                             |
| `Telemetry/`     | Internal Telegram client instrumentation decorator                 | `InstrumentedTelegramBotClient`                                                                                                                                                  |

### `src/Trivium.AspNetCore` (namespace root `Trivium.AspNetCore`)

Root entry points: `TriviumWebhookEndpointExtensions` (`MapTriviumWebhook`), `TriviumWebhookServiceCollectionExtensions`
(`AddTriviumWebhook`) and `TriviumHealthEndpointExtensions` (`MapTriviumHealth`). `Webhooks/` owns the request pipeline
(`TriviumWebhookEndpoint`), endpoint metadata, queued dispatch, queue, concurrency gate and OpenAPI metadata;
`Health/` owns the JSON response writer.

`Trivium.Deduplication`, `Trivium.RateLimiting` and `Trivium.OpenTelemetry` are single-concept packages: the package
root is the concept folder, so their public types and registration extensions stay at the root.
`Trivium.Testing` is a multi-role toolkit rather than a single domain concept, so it splits its independent consumer
roles into role folders instead.

### `src/Trivium.Testing` (namespace root `Trivium.Testing`)

It groups independent test tools by consumer role — building updates, faking the Bot API and hosting in-process
dispatch — rather than subdividing one domain concept.

| Folder      | Owns                                 | Examples                                    |
| ----------- | ------------------------------------ | ------------------------------------------- |
| `Builders/` | Update fixture factories             | `UpdateBuilder`                             |
| `Fakes/`    | In-memory Bot API client             | `FakeTelegramBotClient`                     |
| `Harness/`  | In-process dispatch host and builder | `TriviumTestHost`, `TriviumTestHostBuilder` |

### Compiler extensions

`src/Trivium.Generators` and `src/Trivium.Generators.CodeFixes` follow Roslyn conventions (`Diagnostics/`, `Emission/`,
`Handlers/`, `Routing/`). `src/analyzers/Trivium.Analyzers` and `src/analyzers/Trivium.Analyzers.CodeFixes` are
repository-only analyzer projects targeting `netstandard2.0`.

### Samples and template

Samples are applications organized by entry point and declaration role (`Controllers/`, `Attributes/`, `Enums/`,
`Options/`, `Persistence/`, `Persistence/Models/`, `Persistence/Repositories/`, `Services/`, `ValueObjects/`), with
namespaces mirroring their folders, not by framework concepts. The template content mirrors the small application shape.

## Where does a new type go?

1. Is it a typed identifier value object? → `Identifiers/`, whichever concept consumes it.
2. Is it an exception? → `Exceptions/`.
3. Is it a type user code constructs, derives from or calls directly? → the package's root namespace. This set stays
   small; everything that describes or supports it goes to a concept folder.
4. Otherwise: which concept owns it, and would a reader look for it there? → that concept folder. This includes its
   enums, attributes, interfaces and extension classes. A concept's large, homogeneous authoring group may sit in its
   `<Role>/` subfolder (rule 3).
5. Does it span two concepts? Decide by **what constructs or owns** the type, not by who calls it.
6. Does a concept folder start holding unrelated sub-workflows? Split it into a second concept folder rather than
   letting it become `Models/` again.

## Test layout

Tests are grouped by behavior scenario and the project they exercise instead of mirroring production folders. In
`tests/Trivium.Tests`, `Scenarios/` is split by package/project name and then by concern, with the namespace mirroring
the folder:

```text
tests/Trivium.Tests/
  Scenarios/
    Core/                    core Trivium package scenarios
      Context/               context tests
      Coverage/              golden update dispatch
      Dispatch/              dispatcher, ingress, performance
      Exceptions/            consolidated exception tests
      Routing/               route shapes, matching, route table, arguments, attributes
      Telemetry/             core telemetry activities/metrics
      Updates/               update envelope, actor resolution, kinds, identifiers
      WebApps/               Mini App initData validation
    Hosting/                 Trivium.Hosting scenarios
      Bots/                  registry, identity resolution
      Commands/              command sync and registration
      Health/                health tracker, checks, registration
      Logging/               log scopes, error handler, banner
      Polling/               polling worker, lifecycle, retry, multi-bot polling
      RateLimiting/          outbound request seam and client decorator
      Registration/          AddTrivium, bots, dispatchers, polling, resilience configuration
      Resilience/            graceful degradation
      Telemetry/             Telegram client decorator
    AspNetCore/              webhook endpoint/ack/queue/management/telemetry, health endpoint
    Deduplication/           dedup contract, filter, in-memory, telemetry, registration
    RateLimiting/            in-memory limiter and registration
    OpenTelemetry/           OpenTelemetry registration
    Testing/                 test host, helpers and update builder
    Architecture/            dependency rules, reflection and host-path IL scans
    Documentation/           reference-document drift checks
    FoundationTests.cs
  Applications/             ITriviumApplication doubles used by hosting scenarios
  Collectors/               activity, metric and log collectors
  ErrorHandlers/            custom IUpdateErrorHandler doubles
  Fakes/                    specialized ITelegramBotClient and logger doubles
  Fixtures/                 xUnit collection definitions and coverage golden JSON
  Guards/                   custom IUpdateGuard doubles
  Lifetimes/                IHostApplicationLifetime double
  Middlewares/              custom IUpdateMiddleware double
  Probes/                   scoped probe service doubles
  Utilities/                IL scanner, repository-root resolver and context test support
```

The test project imports these top-level support namespaces as global `Using` entries; scenario test files do not
repeat those usings. `Trivium.Testing` is consumed through its role namespaces: `Trivium.Testing.Builders` for
`UpdateBuilder`, `Trivium.Testing.Fakes` for `FakeTelegramBotClient` and `Trivium.Testing.Harness` for
`TriviumTestHost`/`TriviumTestHostBuilder`.

The other test projects follow the same scenario-first shape:

```text
tests/Trivium.Generators.Tests/
  Scenarios/{CodeFixes,Diagnostics,Emission,Generation,HandlerShape,Routing}/ + FoundationTests.cs
  Harness/       GeneratorTestHost, CodeFixTestHost
  Builders/      SyntheticRouteSource
  Fixtures/      generation-cost.json baseline
tests/Trivium.Analyzers.Tests/
  Scenarios/<Rule>/ (analyzer and code-fix tests only)
  Harness/       AnalyzerHarness
  Builders/      AnalyzerSource and per-rule source builders
tests/Trivium.IntegrationTests/
  Scenarios/Webhooks/ + FoundationTests.cs
  Applications/  ITriviumApplication doubles, including dedup scenarios
  Harness/       WebhookHost, HostTestSupport, HostPingController, TestAuthenticationHandler
  Utilities/     WebhookTestSupport
tests/Trivium.Sample.Tests/
  Scenarios/{Business,Configuration,MultiBot,Persistence,Polling,Webhooks}/ + FoundationTests.cs
  Fakes/         DelegateIngressFilter
  Fixtures/      PersistenceFixture, collection definition, DatabaseLease
  Utilities/     WebhookTestSupport
```

Each test project keeps its support code in concrete top-level role folders (`Applications`, `Collectors`,
`ErrorHandlers`, `Fakes`, `Fixtures`, `Guards`, `Harness`, `Lifetimes`, `Middlewares`, `Probes`, `Utilities`, or
`Builders`) instead of mixing unrelated helpers in one folder. `Scenarios/` folders contain only `*Tests.cs` files;
helpers and fixtures live in those top-level role folders.

## Exceptions to the rules

`Trivium.Testing` is a toolkit whose root-level role folders (`Builders/`, `Fakes/`, `Harness/`) group independent
consumer tools rather than one concept. The compiler extensions — `src/Trivium.Generators`,
`src/Trivium.Generators.CodeFixes` and `src/analyzers` — keep their own layout (Roslyn conventions). Samples are
applications and are organized by declaration role as noted above; the template content is generated application code.
