---
title: Project structure
last_reviewed: 2026-12-18
code_globs:
  - src/**
  - tests/**
---

# Project structure

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Architecture](architecture.md) · [Quality gates](quality.md) · [Docs index](../README.md) ·
[Roadmap](../plan/roadmap.md)

Folders become namespaces, and namespaces are public API. A consumer does not think "I need a model"; they think "I
need to handle an update". So a folder answers **which part of the framework owns this type**, not "what kind of
declaration is it". Folder names that describe a shape — `Models/`, `Services/`, `Internal/`, `Shared/`, `Common/` —
have no boundary, so they absorb anything that fits the shape and end up as a misc bucket.

## Rules

1. **A namespace names a concept**, mirroring the roadmap workstreams: `Trivium.Updates`, `Trivium.Routing`,
   `Trivium.Dispatch`.
2. **Two shared families keep their own folder**, because their members describe the same thing rather than one
   workflow: `Trivium.Identifiers` (every typed identifier, including `RouteId` although only routing consumes it) and
   `Trivium.Exceptions` (the error hierarchy).
3. **No root folder for a declaration kind.** Enums, extension classes, attributes, delegates and interfaces live
   with the concept they serve: `UpdateKind` and `UpdateKindExtensions` with the update model, `IUpdateGuard` with
   dispatch. An extension class sits next to the type it extends. A concept may group one of its roles into
   `<Concept>/<Role>/` with namespace `<Concept>.<Role>` when the group is large, homogeneous and meaningful only
   inside that concept — `Routing/Attributes/` is the only case today. The subfolder holds only members of its parent
   concept; a type that belongs to another concept gets that concept's folder. Root-level `Attributes/`, `Models/`,
   `Services/`, `Internal/`, `Shared/` and `Common/` stay forbidden.
4. **A concept folder owns one model and its construction**, not the pipeline that consumes it. `UpdateResolver` builds
   the envelope, so it lives with the update model; the dispatcher that calls it does not.
5. **Visibility is not a role.** A public or internal type lives in the folder for its concept; the `internal` modifier
   hides it from the contract, not from the folder. The public API snapshot records only `public` types.
6. **The namespace mirrors the folder** (`IDE0130`). The namespace root is the package: `Trivium` for the kernel,
   `Trivium.Testing` for the test kit.
7. **One public type per file**, named after the type; file-scoped namespaces.
8. **Folders are not created speculatively.** A concept folder appears with its first type; empty folders are not
   committed.
9. **The namespace root holds entry points only.** A type belongs at the root when user code constructs, derives from
   or calls it directly; `TriviumContext` lives there, `UpdateEnvelope` does not — the dispatcher builds it.
   Everything that describes or supports an entry point lives in its concept folder, and the root stays at a handful of
   files.

## Layout

| Folder                | Owns                                                    | Current examples                                                                                                                                                                           |
| --------------------- | ------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `Updates/`            | The resolved update model, its kinds and construction   | `UpdateEnvelope`, `Actor`, `UserActor`, `UpdateKind`, `UpdateResolver`                                                                                                                     |
| `Bots/`               | The bot identity carried by an update                   | `BotInfo`, `IBotContextAccessor`, `BotContextAccessor`                                                                                                                                     |
| `Routing/`            | Route shapes, matching, route table and command parsing | `Route`, `TemplateRoute`, `MessageRoute`, `CallbackQueryRoute`, `InlineQueryRoute`, `DefaultRoute`, `FallbackRoute`, `RouteMatch`, `RouteMatcher`, `TriviumRouteTable`, `CommandArguments` |
| `Routing/Attributes/` | Compile-time authoring vocabulary for routes            | `[UpdateHandler]`, `[MessageCommand]`, `[Bot]`, `[CommandGroup]`, `[CallbackData]`                                                                                                         |
| `Dispatch/`           | Guards, middleware, invoker, ingress, error handling    | (M1.3) `IUpdateDispatcher`                                                                                                                                                                 |
| `Identifiers/`        | Typed identifier value objects                          | `BotId`, `ChatId`, `RouteId`, `UpdateId`                                                                                                                                                   |
| `Exceptions/`         | The exception hierarchy                                 | `TriviumException`, `MalformedUpdateException`                                                                                                                                             |
| `WebApps/`            | Mini App `initData` validation                          | `WebAppInitData`, `WebAppInitDataValidator`                                                                                                                                                |
| `Telemetry/`          | Activity source, meter and instrumentation helpers      | `TriviumTelemetry`                                                                                                                                                                         |

`src/Trivium/` is the `Trivium` namespace and holds entry-point types only; it stays empty until the first one lands.

`Trivium.Hosting` follows the same rule. `AddTrivium` and `ITriviumApplication` stay at the root as entry points;
`Configuration/` owns the builders, options and transport enum (`TriviumBuilder`, `BotBuilder`, `TriviumOptions`,
`BotOptions`, `BotTransport`), `Bots/` owns the immutable registry (`IBotRegistry`, `BotDescriptor`), `Logging/` owns the
default error handler, the update log scope and the startup banner, `Telemetry/` owns the internal
`InstrumentedTelegramBotClient`, and `RateLimiting/` owns the outbound limiter seam (`IOutboundRateLimiter`,
`OutboundRequest`, `OutboundRateLimitResult`) plus the internal `RateLimitedTelegramBotClient`. Polling, command sync,
webhooks and health checks have their own concepts (`Polling/`, `Commands/`, `Webhooks/`, `Health/`).

`Trivium.RateLimiting` is the optional policy package: its root holds the Telegram-aware in-memory limiter, the options
and the registration extension (same shape as `Trivium.Deduplication`). A shared backend lives in application code.

## Where does a new type go?

1. Is it a typed identifier value object? → `Identifiers/`, whichever concept consumes it.
2. Is it an exception? → `Exceptions/`.
3. Is it a type user code constructs, derives from or calls directly? → the root `Trivium` namespace. This set stays
   tiny; everything that describes or supports it goes to a concept folder.
4. Otherwise: which workstream owns it, and would a reader look for it there? → that concept folder. This includes its
   enums, attributes, interfaces and extension classes. A concept's large, homogeneous authoring group may sit in its
   `<Role>/` subfolder (rule 3).
5. Does it span two concepts? Decide by **what constructs or owns** the type, not by who calls it.
6. Does a concept folder start holding unrelated sub-workflows? Split it into a second concept folder rather than
   letting it become `Models/` again.

## Test layout

Tests mirror the concept folder of the type under test: `tests/Trivium.Tests/<Concept>/<Type>Tests.cs`, or
`<Concept>/<Role>/<Type>Tests.cs` when the type lives in a role subfolder, with the test namespace mirroring it
(`Trivium.Tests.Updates`, `Trivium.Tests.Routing.Attributes`). When an internal type is only observable through a
public seam, test it under the seam's folder — `ActorResolutionTests` sits in `Updates/` because it asserts
`UpdateEnvelope.Create`. Checks that span projects — `ArchitectureTests`, `FoundationTests` — stay at the test project
root.

`Trivium.Testing` is a small kit with a single namespace: `UpdateBuilder` and `FakeTelegramBotClient` live at its root,
so consumers write one `using Trivium.Testing;`.

Shared non-fixture test helpers live under `Infrastructure/` with namespace `Trivium.Tests.Infrastructure`; `Fixtures/`
holds xUnit fixtures such as collection definitions.

## Exceptions to the rules

The compiler extensions — `src/Trivium.Generators`, `src/Trivium.Generators.CodeFixes` and `src/analyzers` — keep
their own layout (Roslyn conventions).
Samples are applications and are organized by entry point and declaration role (`Controllers/`, `Attributes/`,
`Models/`, `Persistence/`, `Services/`), with namespaces mirroring their folders, not by framework concepts.
