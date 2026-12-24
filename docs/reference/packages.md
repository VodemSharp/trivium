---
title: Packages and repository projects
last_reviewed: 2026-12-23
code_globs:
  - src/**
  - samples/**
  - Directory.Build.props
  - Directory.Build.targets
  - Directory.Packages.props
---

# Packages and repository projects

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Architecture](../fundamental/architecture.md) ·
[Project structure](../fundamental/structure.md) · [Quality gates](../fundamental/quality.md) · [Roadmap](../plan/roadmap.md)

This page is the canonical map of the package IDs, their responsibilities and the application projects in this
repository.

## Baseline

- **Target framework:** `net10.0` for packages, samples and tests. The generator and repository analyzers target
  `netstandard2.0` because the compiler loads them in host processes.
- **Telegram baseline:** `Telegram.Bot 22.10.5.2` (Bot API 10.5). The public Bot API client remains
  `ITelegramBotClient`; Trivium adds routing, dispatch and hosting around it.
- **Version:** development packages are `1.0.0-dev`; the `v1.0.0` git tag produces `1.0.0`. There are no preview
  releases.
- **AOT/trimming:** every packable framework library sets `IsAotCompatible`, `IsTrimmable` and `EnableTrimAnalyzer` as
  a reflection/trimming discipline, not as a promise to publish Native AOT binaries; see
  [AOT and trimming](../fundamental/aot.md).

## Framework packages

| Package                 | Responsibility                                                                                                                                                                                                                                       | Namespace / entry points                                                                                                                                                                                                                           | Depends on                                                                                         |
| ----------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------- |
| `Trivium`               | Contexts, update model, route model and matcher, dispatcher, ingress seam, guards, middleware, handler attributes, command arguments, context helpers, telemetry primitives, Mini App validation                                                     | `Trivium`, `Trivium.Updates`, `Trivium.Routing`, `Trivium.Dispatch`, `Trivium.Bots`, `Trivium.Telemetry`, `Trivium.WebApps`                                                                                                                        | `Telegram.Bot`, `Microsoft.Extensions.DependencyInjection.Abstractions`                            |
| `Trivium.Hosting`       | `AddTrivium<TApplication>`, bot options and fluent builder, immutable bot registry, identity resolution, lifecycle, polling, command sync, webhook management, health checks, logging, logging scopes, outbound limiter seam, client instrumentation | `Trivium.Hosting`, `Trivium.Hosting.Configuration`, `Trivium.Hosting.Bots`, `Trivium.Hosting.Polling`, `Trivium.Hosting.Commands`, `Trivium.Hosting.Webhooks`, `Trivium.Hosting.Health`, `Trivium.Hosting.RateLimiting`, `Trivium.Hosting.Logging` | `Trivium`, `Microsoft.Extensions.*`                                                                |
| `Trivium.AspNetCore`    | Webhook endpoint mapping, secret/IP validation, request limits, bounded enqueue, concurrency gate, JSON health endpoint, OpenAPI metadata                                                                                                            | `MapTriviumWebhook`, `AddTriviumWebhook`, `MapTriviumHealth`                                                                                                                                                                                       | `Trivium.Hosting`, ASP.NET Core framework reference                                                |
| `Trivium.Deduplication` | `IUpdateDeduplicator`, deduplication ingress filter, bounded in-memory implementation, options, `AddDeduplication()`                                                                                                                                 | `Trivium.Deduplication`                                                                                                                                                                                                                            | `Trivium.Hosting`, `Microsoft.Extensions.*`                                                        |
| `Trivium.RateLimiting`  | Telegram-aware in-memory `IOutboundRateLimiter`, options, `AddOutboundRateLimiting()`                                                                                                                                                                | `Trivium.RateLimiting`                                                                                                                                                                                                                             | `Trivium.Hosting`, `Microsoft.Extensions.*`                                                        |
| `Trivium.OpenTelemetry` | `WithTriviumInstrumentation()` registers the `Trivium` activity source and meter with an OpenTelemetry pipeline                                                                                                                                      | `Trivium.OpenTelemetry`                                                                                                                                                                                                                            | `Trivium`, `OpenTelemetry`, `OpenTelemetry.Extensions.Hosting`                                     |
| `Trivium.Testing`       | `FakeTelegramBotClient`, `UpdateBuilder`, `TriviumTestHost`, `TriviumTestHostBuilder`                                                                                                                                                                | `Trivium.Testing.Builders`, `Trivium.Testing.Fakes`, `Trivium.Testing.Harness`                                                                                                                                                                     | `Trivium`, `Microsoft.Extensions.DependencyInjection`, `Microsoft.Extensions.TimeProvider.Testing` |
| `Trivium.Generators`    | Incremental source generator and diagnostics for routes, invokers, service maps, command manifests and allowed updates; code fixes ship in the package                                                                                               | Compiler analyzer/generator (`Trivium.Generated.TriviumApplication`)                                                                                                                                                                               | Roslyn (`Microsoft.CodeAnalysis.CSharp`) only                                                      |
| `Trivium.Templates`     | `dotnet new trivium-bot` template with polling/webhook and optional PostgreSQL choices                                                                                                                                                               | `dotnet new trivium-bot`                                                                                                                                                                                                                           | None                                                                                               |

The generator has no consumer-facing API snapshot: it is compiler-only and ships under `analyzers/dotnet/cs`.
`Trivium.Templates` ships content files only. Every other library has `PublicAPI.Shipped.txt` and
`PublicAPI.Unshipped.txt` files checked by `Microsoft.CodeAnalysis.PublicApiAnalyzers`.

## Dependency direction

- `Trivium` references only `Telegram.Bot` and DI abstractions. It never references hosting, ASP.NET Core, telemetry,
  a database driver, `Trivium.Deduplication` or `Trivium.RateLimiting`.
- `Trivium.Hosting` references `Trivium` plus `Microsoft.Extensions.*`. It owns the outbound limiter seam and never
  references a policy package.
- `Trivium.AspNetCore` references `Trivium.Hosting` and ASP.NET Core; it never references `Trivium.Deduplication` or
  `Trivium.RateLimiting`.
- `Trivium.Deduplication` and `Trivium.RateLimiting` reference `Trivium.Hosting`; neither references a server client or
  database driver.
- `Trivium.Generators` references Roslyn only. Its code-fix project references Roslyn Workspaces, ships inside the
  generator package and is never a compile dependency of the generator. Neither project references the kernel.
- `Trivium.OpenTelemetry` references `Trivium` and the OpenTelemetry packages.
- No framework project under `src` references Npgsql, Dapper, a database provider or a migration tool. Template content
  under `src/Trivium.Templates/content/` is generated application code and may contain the optional PostgreSQL
  scaffold.

These boundaries are enforced by architecture tests in `tests/Trivium.Tests/Scenarios/Architecture/ArchitectureTests.cs`.

## Application projects

These projects are built and tested but are not packaged as framework assemblies.

| Project                           | Purpose                                                                                                      | Guide                                                            |
| --------------------------------- | ------------------------------------------------------------------------------------------------------------ | ---------------------------------------------------------------- |
| `samples/Trivium.AppHost`         | Aspire AppHost with ephemeral PostgreSQL and Redis, the migration job and the persistence samples            | `samples/Trivium.AppHost/Program.cs`                             |
| `samples/Trivium.Sample.Polling`  | Console polling host: generated routes, guards, command arguments, graceful shutdown                         | [Sample README](../../samples/Trivium.Sample.Polling/README.md)  |
| `samples/Trivium.Sample.MultiBot` | Two polling bots in one host: per-bot route scopes, command manifests and a shared route                     | [Sample README](../../samples/Trivium.Sample.MultiBot/README.md) |
| `samples/Trivium.Sample.Checkout` | Digital pass checkout: Stars callbacks, keyed conversation state, widget queries and Telegram Stars payments | [Sample README](../../samples/Trivium.Sample.Checkout/README.md) |
| `samples/Trivium.Sample.Webhook`  | Minimal API webhook host: secret validation, health JSON, concurrency limits and rotation examples           | [Sample README](../../samples/Trivium.Sample.Webhook/README.md)  |
| `samples/Trivium.Sample.Business` | Webhook host for routing, helpers, business messages, Stars, gifts, Stories and queries                      | [Sample README](../../samples/Trivium.Sample.Business/README.md) |
| `samples/Trivium.Sample.Postgres` | Application-owned PostgreSQL schema, DbUp migration, Dapper repository and state guard                       | [Sample README](../../samples/Trivium.Sample.Postgres/README.md) |
| `samples/Trivium.Sample.Redis`    | Shared Redis deduplicator and outbound rate limiter backends                                                 | [Sample README](../../samples/Trivium.Sample.Redis/README.md)    |
| `src/Trivium.Templates/content`   | Generated application scaffold for `dotnet new trivium-bot`                                                  | [Template README](../../src/Trivium.Templates/content/README.md) |

All seven sample apps and the generated template use `Microsoft.NET.Sdk.Web`; `Trivium.AppHost` uses
`Aspire.AppHost.Sdk/13.6.5`. Samples own their configuration, schema and stores; the framework ships no database layer.
