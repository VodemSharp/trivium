---
title: Roadmap & milestones
last_reviewed: 2026-12-30
---

# Trivium — Roadmap and milestones

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Architecture](../fundamental/architecture.md) ·
[Packages](../reference/packages.md) · [Quality gates](../fundamental/quality.md) ·
[Testing](../fundamental/testing.md) · [Security](../reference/security.md) ·
[Observability](../reference/observability.md) · [Resilience](../reference/resilience.md)

## How to read this plan

- There are **no calendar estimates**. The project is completeness-driven, not schedule-driven.
- Each milestone is an **outcome**, not a checklist. Completed workstreams are condensed below; only work that remains
  open is listed in detail.
- **Scope size** is relative effort only: `S` (small), `M` (medium), `L` (large), `XL` (very large).
- A milestone is not done until its exit criteria and the
  [Global definition of done](#Global%20definition%20of%20done) both pass.
- There is **one public release**: 1.0, published only when every milestone is complete. No milestone is closed with a
  known P0/P1 defect or a disabled gate.

## Locked decisions

These decisions shape every milestone. Changing one requires explicit review and a docs update in the same change.

| Area                | Decision                                                                                                                                                                                                                                               |
| ------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Runtime             | .NET 10 only (`net10.0`).                                                                                                                                                                                                                              |
| Bot API             | `Telegram.Bot 22.10.5.2` / Bot API 10.5 baseline; track newer 22.x releases with a compatibility matrix.                                                                                                                                               |
| API shape           | Attributes + incremental source generator are the only route-authoring model; the generated `TriviumRouteTable` is registered explicitly. No runtime reflection in routing, dispatch or DI registration.                                               |
| Handlers            | Closed signature set: `TriviumContext`, one typed payload, one `CancellationToken`, `CommandArguments`. Returns `Task`/`Task<T>`/`ValueTask`/`ValueTask<T>`.                                                                                           |
| Routing             | Update kind → exact template → most specific template → default → fallback. One handler per update; fan-out is not supported, so multiple concerns compose explicitly.                                                                                 |
| Guards              | A denied route stops. It never falls through to another route, default route or unfiltered list.                                                                                                                                                       |
| Core                | Stores nothing. No users, state, schema or database types in `Trivium`; ingress filters are the seam, not a policy.                                                                                                                                    |
| Hosting             | `Trivium.Hosting` (DI, polling, multi-bot) and `Trivium.AspNetCore` (webhook) are separate packages. Host configuration is fluent (`AddBot`, `UsePolling`, `UseWebhook`, `WithToken`, `WithCommandSync`, …).                                           |
| Multi-bot           | First-class: keyed DI, immutable registry, per-bot routes, transports, commands and data partitions.                                                                                                                                                   |
| Persistence         | Application-owned. No schema, stores, migrations or state API ship with the framework. PostgreSQL and Redis-compatible samples demonstrate the patterns.                                                                                               |
| Dedup               | Policy in its own package: `Trivium.Deduplication` ships `IUpdateDeduplicator`, the filter, an in-memory implementation and `AddDeduplication()`. Core exposes only `IUpdateIngressFilter` and `IngressOutcome`. A shared backend is application code. |
| Rate limiting       | Seam in `Trivium.Hosting` (`IOutboundRateLimiter`, `OutboundRequest`, `OutboundRateLimitResult`); `Trivium.RateLimiting` ships the Telegram-aware in-memory limiter and `AddOutboundRateLimiting()`. A shared/distributed backend is application code. |
| Broadcast           | Not a framework helper. Sending to many chats stays application code over `ITelegramBotClient` with application-owned pacing, progress, cancellation and delivery records, paired with the outbound rate limiter.                                      |
| Local orchestration | Aspire AppHost with PostgreSQL and Redis for the persistence and Redis samples; Aspire.Hosting.Testing for `Trivium.Sample.Tests`.                                                                                                                     |
| Authorization       | Not provided. Trivium evaluates guards but ships no role or permission model; applications implement `IUpdateGuard` against their own principal.                                                                                                       |
| Query data          | Callback and widget query data are matched by colon-separated templates; no payload codec or version field ships. Applications may version paths with a segment such as `v1:`.                                                                         |
| Webhooks            | Secret validation in 1.0; the ingress verdict makes transports dedup-agnostic: `Acknowledge` → 200, `Defer` → 409. Durable outbox is deferred.                                                                                                         |
| AOT                 | AOT/trimming-safe design from day one to keep reflection and trim hazards out of the runtime path; full Native AOT publish validation is not part of 1.0 and is not a committed post-1.0 deliverable.                                                  |
| Packages            | Fine-grained: `Trivium`, `Trivium.Deduplication`, `Trivium.RateLimiting`, `Trivium.Hosting`, `Trivium.AspNetCore`, `Trivium.Generators`, `Trivium.OpenTelemetry`, `Trivium.Testing`, `Trivium.Templates`.                                              |
| Process             | Repository conventions: `.slnx`, central packages, warnings as errors, banned APIs, xunit.v3/MTP, GitHub Actions, XML docs, docs tooling (link/anchor/structure/freshness). The docs site is Nuxt SSG in `site/`; repo docs are not consumed by it.    |
| Time                | `TimeProvider` and `DateTimeOffset` everywhere.                                                                                                                                                                                                        |
| License             | MIT.                                                                                                                                                                                                                                                   |

## Global definition of done

Every milestone must satisfy all of these before it is closed:

1. `dotnet build Trivium.slnx` is **0 warnings** with `TreatWarningsAsErrors=true`.
2. `dotnet format Trivium.slnx --verify-no-changes` is clean.
3. New public APIs have XML documentation; the public-API snapshot is updated intentionally.
4. Unit tests cover the new behavior; integration tests cover new infrastructure; generator changes have snapshot and
   analyzer tests.
5. Every new `CancellationToken` is flowed; every new I/O call is cancellable.
6. No new `DateTime.Now/UtcNow`, `Task.Result`, `Thread.Sleep`, `new HttpClient()`, `async void`, Newtonsoft.Json or
   runtime reflection in a dispatch path (enforced by banned symbols + IL scan).
7. Logs are structured, scoped (`BotId`, `UpdateId`) and contain no message text, tokens or user PII by default.
8. Docs are updated in the same change: fundamental guide, reference matrix and plan notes where relevant.
9. Package output is deterministic, symbol-bearing, XML-doc-bearing and passes `dotnet pack` validation.
10. The change is reviewed against the [security checklist](../fundamental/quality.md#Security%20checklist) when it
    adds network, persistence or auth surface.

## Milestones at a glance

| Milestone             | Status      | Outcome                                                                                                                                              |
| --------------------- | ----------- | ---------------------------------------------------------------------------------------------------------------------------------------------------- |
| **M0** Foundation     | Complete    | Buildable, testable, analyzable framework skeleton with CI, `AGENTS.md` and docs                                                                     |
| **M1** Kernel         | Complete    | Deterministic routing and dispatch with zero reflection; fake-update tests                                                                           |
| **M2** Generator      | Complete    | Attribute-first handlers compile to route tables, invokers, DI, commands and diagnostics                                                             |
| **M3** Hosting        | Complete    | DI, multi-bot registry, polling workers, command sync, health and graceful shutdown                                                                  |
| **M4** Webhook        | Complete    | Secure ASP.NET Core webhook endpoint with ingress verdict, limits and management                                                                     |
| **M5** Deduplication  | Complete    | `Trivium.Deduplication`: contract, filter, in-memory default, contract tests                                                                         |
| **M6** Persistence    | Complete    | PostgreSQL schema/store/guard and Redis dedup/rate-limit sample backends                                                                             |
| **M7** Coverage       | Complete    | Every Telegram.Bot update type routed and typed; Telegram feature coverage                                                                           |
| **M8** Observability  | Complete    | OTel traces/metrics/logs, resilience, load and security tests                                                                                        |
| **M9** Samples & docs | In progress | Samples, templates and Nuxt guides in place; stateful forms recipe, persistence/retention guide, clean-machine verification and API reference remain |
| **M10** 1.0           | Planned     | API frozen, packages signed and published, all gates green                                                                                           |

## Completed milestones (condensed)

Detailed old task checklists were removed during the docs cleanup. Residual open follow-ups found while archiving them are
tracked in [9.4 Residual engineering follow-ups](#9.4%20Residual%20engineering%20follow-ups).

| Milestone | Delivered                                                                                                                                                                                                       | Evidence                                                                                                                       |
| --------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------ |
| **M0**    | Solution and central build/analyzer configuration, format/ReSharper/banned symbols, CI workflows, packaging metadata, contributor docs and docs tooling                                                         | `Directory.Build.*`, `.github/workflows/`, [Quality gates](../fundamental/quality.md)                                          |
| **M1**    | Typed identifiers, `UpdateKind`, actor/chat resolution, route model and precedence matcher, guarded/middleware dispatch pipeline, ingress seam, allocation tests                                                | [Architecture](../fundamental/architecture.md), [Routing](../fundamental/routing.md), `Trivium.Tests`                          |
| **M2**    | `[UpdateHandler]` hierarchy and controller attributes, incremental generator artifacts, `TRIVIUM0001`–`TRIVIUM0017`, code fixes, snapshots, perf baseline, smoke                                                | [Generator](../fundamental/generator.md), [Diagnostics](../reference/diagnostics.md)                                           |
| **M3**    | `AddTrivium`, immutable bot registry, identity resolution, polling worker, lifecycle, command sync and localization, health checks, logging scopes, drain                                                       | [Hosting](../fundamental/hosting.md), `samples/Trivium.Sample.MultiBot`                                                        |
| **M4**    | Webhook endpoint, constant-time secret validation/rotation, IP allowlist, body/depth limits, `AfterProcess`/`AfterEnqueue`, concurrency gate, webhook management, OpenAPI metadata, JSON health                 | [Hosting](../fundamental/hosting.md), [Security](../reference/security.md), `samples/Trivium.Sample.Webhook`                   |
| **M5**    | `IUpdateIngressFilter` integration, `IUpdateDeduplicator`, in-memory lease/window/capacity implementation, dispatcher complete/abandon hooks, contract tests                                                    | [Deduplication](../reference/deduplication.md)                                                                                 |
| **M6**    | PostgreSQL sample schema/migration/Dapper repository/state guard, Redis shared deduplicator and outbound rate limiter, Aspire AppHost and persistence tests                                                     | `samples/Trivium.Sample.Postgres`, `samples/Trivium.Sample.Redis`, `Trivium.AppHost`, `Trivium.Sample.Tests`                   |
| **M7**    | All 29 update kinds routed and typed, Telegram coverage matrix, context helpers, `WebAppInitDataValidator`, localized command manifest, golden fixtures, business and Checkout samples                          | [Telegram coverage](../reference/telegram-coverage.md), `samples/Trivium.Sample.Business`, `samples/Trivium.Sample.Checkout`   |
| **M8**    | `Trivium.OpenTelemetry`, activities/metrics/logs/redaction tests, Telegram 429 retry, outbound rate limiting, polling backoff/circuit breaker, webhook backpressure, security checklist sign-off and PII policy | [Observability](../reference/observability.md), [Resilience](../reference/resilience.md), [Security](../reference/security.md) |

## M9 — Samples, templates and documentation

**Goal:** a new user can go from zero to a running, testable bot in minutes; an operator can run it in production; a
contributor or agent can understand every design decision.

**Depends on:** M2–M8. **Scope size:** L.

### Completed in M9

- **9.1 Samples:** `Trivium.Sample.Polling`, `Trivium.Sample.Webhook`, `Trivium.Sample.MultiBot`,
  `Trivium.Sample.Business`, `Trivium.Sample.Checkout`, `Trivium.Sample.Postgres` and `Trivium.Sample.Redis`
  each have a README, environment/user secret instructions and fake-client/sample tests; `Trivium.AppHost` orchestrates
  the container-backed samples. All are built and tested in CI with no hardcoded tokens or production connection
  strings.
- **9.2 Templates:** `dotnet new trivium-bot` with `--transport polling|webhook` and `--persistence none|postgres`;
  polling exposes `/health`, webhook adds `Trivium.AspNetCore`, secret configuration, endpoint and JSON health; the
  PostgreSQL option scaffolds an application-owned migration, DbUp migrator, Dapper store and `/state`/`/clear` commands;
  template includes appsettings and a health endpoint; template version matches package version; generated projects use
  explicit `1.0.0-dev` package versions and environment-variable setup.
- **9.3 Documentation:** focused fundamental/reference/plan docs, canonical docs index and agent router,
  implemented-behavior audit, condensed roadmap and docs structure checks; Nuxt static site in `site/` with Vue page
  components, custom layout, theme, landing page and 404; human-first concepts with SVG diagrams; polling and webhook
  quickstarts; eight recipe cookbook pages; operations guides for configuration, webhooks, scaling and observability
  with rendered static SVG dashboard charts; C# examples compiled by `site/snippets/Trivium.Docs.Snippets.csproj`;
  built-site link/anchor checker and docs CI integration. VitePress removed.

### Remaining workstreams

#### 9.3 Documentation

- [ ] Quickstart clean-machine verification: re-run both guides from a clean machine with a real bot token once public
      packages are available (content is written against the template source; end-to-end verification remains open).
- [x] Cookbook: callback keyboards, pagination, media, payments, business bots, localization, multi-bot and testing.
- [ ] Stateful forms recipe once conditional route matching lands.
- [x] Operations runbook: configuration reference, webhook setup/rotation, scaling, health and dashboards.
- [ ] Persistence, migration rollback/backup and retention guide.
- [x] Observability documentation: rendered charts/dashboard examples visualizing the documented metrics and traces
      (the sample PromQL queries are in [Observability](../reference/observability.md)).
- [x] Guide site delivered with the Nuxt migration (landing, concepts, quickstarts, cookbook and operations pages).
- [ ] XML docs audit on all public APIs; DocFX API reference.
- [x] Docs CI: code snippet compilation via `site/snippets/Trivium.Docs.Snippets.csproj` compiled by `Trivium.slnx`,
      plus structure, link/anchor, built-site link/anchor, freshness and markdown-format checks.

#### 9.4 Residual engineering follow-ups

Carried over from older milestone checklists rather than discarded:

- [ ] Coverage collection via Microsoft.Testing.Platform extensions (not Coverlet), with line and branch reports (M0 item).
- [ ] `PublishTrimmed=true` analysis/publish check on a sample host app (M2 item).
- [ ] Sample-level interface/IL scan for reflection and async hazards (M2 item).
- [ ] Complete graceful shutdown order: stop intake → drain → dispose clients → flush telemetry (polling drain is
      implemented; client disposal and telemetry flush remain).

### Deliverables

- Seven runnable samples (`Polling`, `Webhook`, `MultiBot`, `Business`, `Checkout`, `Postgres`, `Redis`) plus
  `Trivium.AppHost`.
- `dotnet new trivium-bot` template.
- Nuxt docs site in `site/` (built and deployed by the docs workflows) with quickstarts, cookbook, concepts and
  operations runbook.

### Exit criteria

- [ ] A clean machine can run the quickstart in under 10 minutes, including a real bot token.
- [x] Every sample builds and its tests pass in CI.
- [x] Docs site builds with zero broken links (Nuxt typecheck/build and built-site link/anchor check in CI); the current build reports zero warnings.
- [x] Every public type/member has XML docs (`CS1591` enforced; XML docs generated per package).
- [ ] Operations guide covers webhook secret rotation, migration rollback/backup and retention.
- [x] No sample or doc contains a real token, secret or production connection string.

### Risks / watchouts

- Docs drift. Mitigation: docs are part of the definition of done; docs index/structure checks and freshness report; the
  feature matrix is checked in CI.
- Samples rot with API changes. Mitigation: samples are part of the build and test matrix from M9 onward.
- Too many samples. Mitigation: seven focused samples; cookbook covers variants.

---

## M10 — Release 1.0

**Goal:** freeze the public API, validate the complete product, publish signed packages and a supported documentation
set.

**Depends on:** M0–M9. **Scope size:** M.

### Workstreams

#### 10.1 API freeze and compatibility

- [ ] Public API snapshot committed; changes require explicit review.
- [ ] `Microsoft.DotNet.ApiCompat` (or equivalent) validates package-to-package compatibility.
- [ ] SemVer policy documented: no breaking changes in minor/patch after the plan; deprecation policy with one minor
      release of notice.
- [ ] Obsolete APIs have `[Obsolete]` with a migration message and an analyzer warning.
- [ ] Internal types are `internal`; public types are intentional; no accidental surface from generator output.
- [ ] Nullable annotations audited.
- [ ] Public attributes audited before freeze to ensure each one has generated or runtime behavior.

#### 10.2 Packaging and publishing

- [ ] Package signing (NuGet author/repository signing as available); symbols and SourceLink verified.
- [ ] NuGet trusted publishing from GitHub Actions with a protected environment and manual approval.
- [ ] `README.md` per package; icon; license; repository metadata; release notes.
- [ ] Versioning by git tag; the `v1.0.0` tag produces `1.0.0` packages. No public preview releases.
- [ ] Package validation: install into a clean template, build, run; uninstall cleanly.
- [ ] Dependency version policy documented (minimum Telegram.Bot, supported .NET).

#### 10.3 Final validation

- [ ] Full test matrix: unit, integration, generator, analyzer, architecture, AOT trim analysis, package validation.
- [ ] Security review: webhook, secrets, query data, application SQL, PII, dependency scan.
- [ ] Docs site published; quickstart re-tested from a clean machine.
- [ ] No open P0/P1 issues; P2 issues triaged with owners.
- [ ] Support matrix: .NET 10, Telegram.Bot 22.10.x, Linux x64/arm64; the PostgreSQL and Redis samples target
      PostgreSQL 18 and Redis-compatible servers.
- [ ] `SECURITY.md`, `CONTRIBUTING.md`, `CODE_OF_CONDUCT.md`, issue/PR templates and release process.

#### 10.4 Release notes

- [ ] Architecture overview and package map.
- [ ] Quickstart links.
- [ ] Known limitations: full Native AOT publishing is not validated or supported, no outbox, no distributed queue, no EF adapter.
- [ ] Link to the [Explicitly deferred](#Explicitly%20deferred) section.

### Exit criteria

- [ ] `1.0.0` packages published to nuget.org and install cleanly in a fresh template.
- [ ] CI is green on the release commit; all gates enabled.
- [ ] Public API is frozen and documented.
- [ ] Security checklist signed off.
- [ ] Docs site and quickstarts work from a clean machine.
- [ ] No known P0/P1 defects.
- [ ] Support matrix and limitations are explicit.

---

## Explicitly deferred

Ordered by expected value, not commitment. These capabilities are outside this plan; they are recorded so scope stays
honest.

| Item                                      | Why it is deferred                                                                                                                                                | Notes                                                                                                        |
| ----------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------ |
| **Native AOT publishing support**         | The design avoids reflection and trimming hazards, but shipping Native AOT binaries is not a goal; it would need real publish/run matrices and dependency support | `PublishAot`, single-file, Linux arm64; Telegram.Bot AOT support is the dependency; revisit only if demanded |
| **Durable outbox / queue**                | The plan uses dedup + `AfterProcess`; an outbox is application infrastructure with its own operational docs                                                       | Postgres outbox + background worker; at-least-once                                                           |
| **Horizontal scale beyond shared dedup**  | The shared dedup backend is sample code, not a product; scale also needs idempotent handlers and a documented model                                               | The Redis sample backend supports multi-instance; document the scaling model                                 |
| **First-party stores or adapters**        | Persistence is application code; a first-party store would need schema ownership and a support matrix                                                             | Dapper/Npgsql, EF Core or any other tool written by the application                                          |
| **Runtime route registration**            | Routes come from attributes at compile time; routes from configuration or a database cannot be validated before startup                                           | A table-composition API after 1.0, if a real need appears                                                    |
| **Conversation DSL**                      | The sample's store is enough; a DSL needs design                                                                                                                  | Builder/state-machine layer on top of the application's own store                                            |
| **First-party RBAC / policy engine**      | Applications differ; guards keep authorization application-defined                                                                                                | Custom `IUpdateGuard` implementations, middleware and the app's own principal store                          |
| **Audit log addon**                       | A framework-owned audit table is a policy decision; apps own their audit trail                                                                                    | App store or external log pipeline                                                                           |
| **i18n framework**                        | Command localization is in scope; message localization is application-level                                                                                       | Resource-based `IStringLocalizer` integration                                                                |
| **Admin/diagnostics UI**                  | Not core; could be a separate app                                                                                                                                 | Read-only route/command/health viewer                                                                        |
| **High-level Stars/gifts/payments flows** | The plan is routing + helpers by design                                                                                                                           | Idempotency, receipts, refunds, reconciliation                                                               |
| **Mini App validation helpers**           | Basic `initData` validation is in scope                                                                                                                           | Extended WebApp helpers, prepared messages                                                                   |

---

## Risk register

| Risk                                       | Likelihood | Impact   | Mitigation                                                                                             |
| ------------------------------------------ | ---------- | -------- | ------------------------------------------------------------------------------------------------------ |
| Bot API scope explosion                    | High       | High     | Support-level taxonomy; routing/typed/helper, not full frameworks; matrix-driven milestones            |
| Source generator complexity / IDE slowdown | Medium     | High     | Incremental generator, no retained symbols, snapshot + perf tests, contract-tested route table         |
| Multi-bot route scoping confusion          | Medium     | Medium   | Explicit `[Bot]`, startup route inventory, tests for every combination                                 |
| Sample rot                                 | Medium     | Medium   | Samples are built, migrated and tested in CI on every change                                           |
| Webhook "exactly once" expectations        | High       | High     | Document at-least-once, dedup, idempotent handlers, outbox deferred                                    |
| AOT/trimming hazards in dependencies       | Medium     | Medium   | Trim analyzers and IL scans from day one; AOT-safe design rules; Native AOT publishing is not promised |
| Public API freeze too early                | Medium     | High     | API snapshot, design review, internal dogfooding before 1.0                                            |
| Docs drift                                 | High       | Medium   | Docs in definition of done, docs index/structure checks, freshness report, samples in CI               |
| Dedup backends diverge                     | Medium     | Medium   | Shared contract tests; the in-memory implementation is the reference semantics                         |
| Security/PII incident                      | Low        | Critical | Secret validation, redaction tests, security checklist, dependency scanning                            |

---

## Milestone review checklist

Use this at the end of every milestone:

- [ ] Exit criteria met and evidenced (test names, docs links).
- [ ] Global definition of done satisfied.
- [ ] Public API reviewed for naming, nullability, cancellation and XML docs.
- [ ] Docs updated (fundamental, reference, plan) and [docs index](../README.md) complete.
- [ ] Locked decisions reviewed; any change is recorded in this document.
- [ ] Risk register reviewed; new risks added.
- [ ] Packages build and install-test from a local feed.
- [ ] Retro notes: what was harder than expected, what to change in the next milestone.
