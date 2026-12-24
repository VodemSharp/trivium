---
title: Testing
last_reviewed: 2026-12-22
code_globs:
  - tests/**
  - src/Trivium.Testing/**
  - scripts/smoke/**
---

# Testing

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Quality gates](quality.md) · [Architecture](architecture.md) · [Routing](routing.md) ·
[Handlers](handlers.md) · [Docs index](../README.md) · [Roadmap](../plan/roadmap.md)

Tests run on `xunit.v3` and Microsoft.Testing.Platform only. There is no VSTest adapter, no
`Microsoft.NET.Test.Sdk`, no Coverlet collector and no test-settings XML.

## Test projects

| Project                    | Scope                                                                                                                                                                                                                                                                                       |
| -------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Trivium.Tests`            | Unit: routing, dispatch, guards, middleware, context, arguments, helpers, dedup, rate limiting, telemetry, architecture and IL scans                                                                                                                                                        |
| `Trivium.Analyzers.Tests`  | In-house analyzer diagnostics and code fixes                                                                                                                                                                                                                                                |
| `Trivium.Generators.Tests` | Generator snapshots, incremental behavior, diagnostics, code fixes, cost baseline and generation performance                                                                                                                                                                                |
| `Trivium.Generators.Smoke` | Design-time compile and framework-dependent `dotnet publish` fixture for the generator (`scripts/smoke/generator.sh`)                                                                                                                                                                       |
| `Trivium.IntegrationTests` | Framework webhook and host lifecycle integration through `TestServer`/`WebApplicationFactory`                                                                                                                                                                                               |
| `Trivium.Sample.Tests`     | Sample options and handlers through generated routes, fake clients and `WebApplicationFactory` for webhook/business hosts, Checkout conversation-state/widget/Stars-payment flow tests, plus Aspire AppHost tests for PostgreSQL schema/repository/migrations and Redis dedup/rate limiting |

## Test architecture

- xunit.v3 runs in-process through Microsoft.Testing.Platform.
- Deterministic tests: no `DateTime.Now`, no real network, no shared database state, no sleeps. Use `TimeProvider`,
  `FakeTimeProvider` and `TaskCompletionSource`/signals instead of delays.
- `Trivium.Testing` provides:
  - `FakeTelegramBotClient` (`Trivium.Testing.Fakes`) — captures requests and returns configured responses;
  - `UpdateBuilder` (`Trivium.Testing.Builders`) — one fixture factory for every `UpdateKind`, with realistic optional
    fields;
  - `TriviumTestHost`/`TriviumTestHostBuilder` (`Trivium.Testing.Harness`) — in-process dispatch with DI, guards,
    middleware, ingress, error handler and fake time;
  - `FakeTimeProvider` (from `Microsoft.Extensions.TimeProvider.Testing`);
  - the in-memory deduplication implementation from `Trivium.Deduplication` for deterministic ingress tests.
- Tests group by project and behavior concern rather than mirroring production folders. In `tests/Trivium.Tests`,
  scenarios live under `Scenarios/<Group>/<Concern>/` with namespaces mirroring that path; project-level test
  support lives in concrete top-level role folders (`Applications/`, `Collectors/`, `ErrorHandlers/`, `Fakes/`,
  `Fixtures/`, `Guards/`, `Lifetimes/`, `Middlewares/`, `Probes/`, `Utilities/`) with global `Using` imports. See [Project structure](structure.md#Test%20layout) for the folder map. `Scenarios/` folders contain only `*Tests.cs` files.
- Other test projects use the same layout: `Scenarios/<Concern>/` for scenario tests only, with top-level role folders
  for support (`Applications/`, `Builders/`, `Fixtures/`, `Harness/`, `Utilities/`).
- Persistence sample tests use the Aspire AppHost (`Aspire.Hosting.Testing`), one migrated template database and one
  cloned database per test where persistence needs isolation. Docker is required for these tests; they are a pre-merge
  gate, not an edit-loop gate.

## Coverage matrix

| Area                     | Required tests                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     |
| ------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Routing                  | Exact, prefix, longest prefix, boundary, case, mention, default, fallback, duplicate, ambiguous, no match, allocation baseline                                                                                                                                                                                                                                                                                                                                                                                                     |
| Dispatch                 | One route, no route, guard deny, ingress verdict, middleware order, cancellation, handler exception, error handler behavior                                                                                                                                                                                                                                                                                                                                                                                                        |
| Actor/chat               | Every update kind that has an actor/chat; malformed payloads; exclusive actor pairs                                                                                                                                                                                                                                                                                                                                                                                                                                                |
| Generator                | Snapshot output, incremental cache, every diagnostic, fixes, 1,000-route performance and allocation baseline, design-time/publish smoke                                                                                                                                                                                                                                                                                                                                                                                            |
| Route data               | Colon-separated templates for callback, widget and shared-widget queries; captures, max size, default and fallback routing                                                                                                                                                                                                                                                                                                                                                                                                         |
| Hosting                  | Start/stop, polling dispatch and retry policy, sequential backpressure, two bots, independent restart, read-only registry, bot context accessor, route scoping, command sync, health, fatal shutdown, graceful drain, log scopes, async-clean host path, config validation, polling verdict mapping                                                                                                                                                                                                                                |
| Webhook                  | Secret correct/wrong/missing/empty/rotated, IP allowlist, content type, unknown bot, oversized, JSON depth, malformed, 200/409 verdict, SetWebhook payload, overwrite-existing skip/replace, same-URL adoption, shutdown delete, GetWebhookInfo health, AfterEnqueue 200/503, ingress-once, graceful drain, handler failure 500, timeout 500, concurrency 503, Retry-After, queue-loss warning, sample E2E, controllers host, route group, auth policy, rate limiting, OpenAPI document, health JSON per bot, dedup and duplicates |
| Deduplication            | Shared contract tests; in-memory lease, expiry, abandon, capacity; dispatcher completion/abandon; webhook 200/409 mapping, enqueue-rejection abandon                                                                                                                                                                                                                                                                                                                                                                               |
| Rate limiting            | Contract registration; in-memory aggregate/private-chat/group windows, queueing, cancellation, expired-window cleanup; Redis shared backend windows                                                                                                                                                                                                                                                                                                                                                                                |
| Observability/resilience | Update activity tags, child spans, metric names/labels, dedup hits/misses, queue depth, Telegram decorator status, redaction, polling circuit breaker, retry configuration, outbound limiter windows/queueing/cancellation/shared backend, graceful degradation                                                                                                                                                                                                                                                                    |
| Persistence samples      | Migration empty → migrate, repeat no-op, schema/index assertions, CLI path; typed/raw payloads, CAS race, parallel flows, chat scoping, purge, cancellation; state guard; AppHost health                                                                                                                                                                                                                                                                                                                                           |
| Telegram coverage        | One test per update kind, golden JSON fixtures, drift and feature-matrix checks, unknown/malformed updates                                                                                                                                                                                                                                                                                                                                                                                                                         |
| AOT/trimming             | Reflection IL scan, host path IL scan, generated-code AOT safety, trimmed library build                                                                                                                                                                                                                                                                                                                                                                                                                                            |
| Architecture             | Dependency direction, forbidden references, ReSharper suppression guard, public API snapshot analyzer                                                                                                                                                                                                                                                                                                                                                                                                                              |

## Architecture tests

- `Trivium` references `Telegram.Bot` and DI abstractions only among its dependencies; not `Trivium.Hosting`,
  `Trivium.AspNetCore`, `Trivium.Deduplication`, ASP.NET Core, telemetry or a database driver.
- `Trivium.Hosting` references `Trivium` only among Trivium projects.
- `Trivium.Deduplication` and `Trivium.RateLimiting` reference `Trivium.Hosting` only among Trivium projects; no server
  client.
- `Trivium.AspNetCore` references `Trivium.Hosting` only among Trivium projects, plus ASP.NET Core; never
  `Trivium.Deduplication` or `Trivium.RateLimiting`.
- `Trivium.OpenTelemetry` references `Trivium`; `Trivium.Testing` references `Trivium`.
- `Trivium.Generators` references Roslyn only; `Trivium.Generators.CodeFixes` references Workspaces and is a build-order
  dependency only.
- No framework project under `src` references Npgsql, Dapper, a database provider or a migration tool; template content
  is generated application code and may include the optional PostgreSQL scaffold.
- No `MethodInfo.Invoke`/`DynamicInvoke`/`Activator.CreateInstance` in dispatch IL (`ReflectionScanTests`).
- No `async void`, fire-and-forget task creation or blocking waits in the `Trivium`/`Trivium.Hosting` path
  (`HostPathScanTests`).
- Sources under `src/` and `samples/` contain no `// ReSharper disable` comments
  (`ArchitectureTests.Sources_DoNotSuppressReSharperInspections`).
- Public API snapshot: `Microsoft.CodeAnalysis.PublicApiAnalyzers` with `PublicAPI.Shipped.txt` and
  `PublicAPI.Unshipped.txt` in every packable library except the generator and template packages. An undeclared public
  symbol is `RS0016` and fails the build, so a public API change always carries an intentional snapshot update.

## Running tests

```bash
# Everything (unit, integration, sample, generator, analyzer)
dotnet test Trivium.slnx

# Release build already produced by CI
dotnet test Trivium.slnx --no-build --configuration Release
```

Microsoft.Testing.Platform filtering:

```bash
dotnet test Trivium.slnx -- -class "*WebhookTests"
dotnet test Trivium.slnx -- -method "*DuplicateUpdate*"
```

Sample persistence tests need Docker for the Aspire AppHost. A local failure caused by an unavailable container runtime
is environmental; CI runs the full matrix with Docker. The generator smoke test is:

```bash
bash scripts/smoke/generator.sh
```
