---
title: Quality gates
last_reviewed: 2026-12-19
code_globs:
  - .editorconfig
  - BannedSymbols.txt
  - Directory.Build.props
  - Directory.Build.targets
  - Directory.Packages.props
  - .github/workflows/**
  - src/analyzers/**
  - tests/**
---

# Quality gates

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Roadmap](../plan/roadmap.md) · [Architecture](architecture.md) ·
[Deduplication](../reference/deduplication.md) · [Diagnostics](../reference/diagnostics.md)

Trivium uses a strict build and review culture designed for a public library. The goal is binary: a rule is either off
or enforced; there is no advisory middle tier that everyone learns to ignore.

## Build system

| Concern      | Choice                                                                             |
| ------------ | ---------------------------------------------------------------------------------- |
| Solution     | `Trivium.slnx` (XML solution, no `.sln`)                                           |
| SDK          | .NET 10 (`global.json`, `rollForward: latestFeature`)                              |
| Target       | `net10.0` only                                                                     |
| Packages     | Central package management in `Directory.Packages.props`                           |
| Shared props | `Directory.Build.props`, `Directory.Build.targets`                                 |
| Warnings     | `TreatWarningsAsErrors=true`                                                       |
| Analysis     | `AnalysisMode=Recommended`, `EnforceCodeStyleInBuild=true`                         |
| Nullability  | `Nullable=enable` everywhere                                                       |
| Docs         | `GenerateDocumentationFile=true`; XML docs required on public API                  |
| AOT          | `IsAotCompatible=true`, `IsTrimmable=true`, `EnableTrimAnalyzer=true` on libraries |
| Formatting   | `dotnet format` + `.editorconfig`; LF; UTF-8                                       |
| Tests        | xunit.v3 on Microsoft.Testing.Platform                                             |
| Containers   | Aspire AppHost (`Aspire.Hosting.Testing`)                                          |
| CI           | GitHub Actions                                                                     |

### `Directory.Build.props` (shape)

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <AnalysisMode>Recommended</AnalysisMode>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <IsAotCompatible>true</IsAotCompatible>
    <IsTrimmable>true</IsTrimmable>
    <EnableTrimAnalyzer>true</EnableTrimAnalyzer>
    <ContinuousIntegrationBuild Condition="'$(CI)' == 'true'">true</ContinuousIntegrationBuild>
    <Deterministic>true</Deterministic>
    <EmbedUntrackedSources>true</EmbedUntrackedSources>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="AsyncFixer" PrivateAssets="all" />
    <PackageReference Include="Microsoft.CodeAnalysis.BannedApiAnalyzers" PrivateAssets="all" />
    <PackageReference Include="Microsoft.VisualStudio.Threading.Analyzers" PrivateAssets="all" />
    <PackageReference Include="Roslynator.Analyzers" PrivateAssets="all" />
    <PackageReference Include="Roslynator.CodeFixes" PrivateAssets="all" />
    <PackageReference Include="Roslynator.Formatting.Analyzers" PrivateAssets="all" />
    <AdditionalFiles Include="$(MSBuildThisFileDirectory)BannedSymbols.txt" />
  </ItemGroup>
</Project>
```

### Commands

```bash
dotnet build Trivium.slnx -c Release
dotnet test Trivium.slnx
dotnet format Trivium.slnx --verify-no-changes
dotnet format analyzers Trivium.slnx --no-restore --severity info
dotnet pack Trivium.slnx -c Release -o artifacts
bash scripts/smoke/generator.sh
```

Integration tests use MTP filtering:

```bash
dotnet test Trivium.slnx -- -class "*WebhookTests"
dotnet test Trivium.slnx -- -method "*DuplicateUpdate*"
```

## Analyzer stack

| Source             | Role                                                               |
| ------------------ | ------------------------------------------------------------------ |
| Built-in `CA*`     | Recommended rules at warning; selected extras promoted             |
| IDE code style     | Naming, `var`, braces, file-scoped namespaces, one type per file   |
| Roslynator `RCS*`  | Selected defensive/formatting rules, deny-by-default               |
| AsyncFixer         | Unnecessary async, unawaited calls, nested tasks, `Task<T>`→`Task` |
| VSTHRD             | Async/threading correctness (`100/103/107/110/114`)                |
| xUnit analyzers    | Serializable theory data so every matrix row stays addressable     |
| BannedApi `RS0030` | Time, blocking, `HttpClient`, Newtonsoft                           |
| In-house rules     | Shipped `TRIVIUM*` diagnostics; repository-only `TRIVSTYLE*` rules |

### ReSharper inspections

Selected solution-wide inspections are promoted to errors in `.editorconfig` (`MemberCanBePrivate` and
`UnusedMemberInSuper` today). Sources under `src/` and `samples/` carry no `// ReSharper disable` comments;
`ArchitectureTests.Sources_DoNotSuppressReSharperInspections` enforces it. When an inspection flags a public
contract member, exercise that member through its declared type in a test — for example read `Actor.Kind` through
`Actor`, not only through `UserActor` or `ChatActor`.

### Banned symbols

`BannedSymbols.txt` must ban at least:

- `DateTime.Now`, `DateTime.Today`, `DateTime.UtcNow`
- `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`
- `Task.Wait`, `Task.WaitAll`, `Task.WaitAny`
- `Task<T>.Result`, `ValueTask<T>.Result`, `TaskAwaiter.GetResult`
- `Thread.Sleep`
- `new HttpClient()`
- Newtonsoft.Json entry points (`JsonConvert`, `JsonSerializer`)
- `MethodInfo.Invoke`, `Delegate.DynamicInvoke` (outside tests/generator)
- `Activator.CreateInstance` (outside tests/framework internals)
- `Console.WriteLine` in libraries (use `ILogger`)

### In-house analyzers

These are the repository's own rules, implemented in `src/analyzers`. They apply to this repository's code only and run
as part of its build. Consumer-facing diagnostics — `TRIVIUM0001`–`TRIVIUM0013` — come from
`Trivium.Generators` and are documented in the [diagnostics reference](../reference/diagnostics.md).

| ID              | Rule                                      |
| --------------- | ----------------------------------------- |
| `TRIVSTYLE0001` | `ct` naming for cancellation tokens       |
| `TRIVSTYLE0002` | Hoist awaited calls out of argument lists |
| `TRIVSTYLE0003` | Object initializer on its own line        |
| `TRIVSTYLE0004` | Blank line after a multi-line statement   |
| `TRIVSTYLE0005` | Hoist awaited calls out of conditions     |
| `TRIVSTYLE0006` | Hoist access on a call or creation result |

Each analyzer rule is either `none` or `warning`; these six are on, so a violation fails the build. A new rule joins
the family together with its fixes.

## C# style conventions

The C# conventions are:

- **Cancellation tokens are named `ct`** — parameters and locals. Two or more tokens in one scope are exempt; `_` is
  allowed for intentionally unused tokens.
- **Hoist awaited calls** out of argument lists and conditions into locals.
- **Prefer block bodies** over expression-bodied methods, lambdas and local functions. Expression bodies are for
  properties.
- **One public type per file**, named after the type. Nested request/response types are allowed for samples/tests.
- **Members are named by what they do**: methods and local functions are verb-first (`ResolveMessageActor`,
  `CreateUserActor`); a noun-only name belongs to a property or a type.
- **Member ordering**: fields precede properties, properties precede constructors, and methods follow. Order field and
  property groups by visibility (`private`, `private protected`, `protected`, `internal`, `protected internal`,
  `public`). Within visibility, fields go `const`, `static readonly`, `static`, `readonly`, mutable; properties go
  `static` before instance. Keep each group contiguous and separate groups with a blank line. Methods are the exception
  to the visibility order: non-private methods precede private methods.
- **File-scoped namespaces**, `using` directives only where needed, no fully qualified names.
- **No tuples anywhere** — not in signatures, returns, fields, locals, dictionaries or priority queues; declare a named
  record or struct.
- **No magic strings**; constants or value objects.
- **Value objects for identifiers** (`BotId`, `UserId`, `ChatId`, `MessageId`, `UpdateId`, `RouteId`).
- **Avoid the null-forgiving operator (`!`)** on possibly-null values. Prefer explicit null checks, pattern matching or
  nullable-flow attributes (`[NotNullWhen(true)]`, `[MaybeNullWhen(false)]`), and have generators emit null checks
  instead of `!`. Deliberate `null!` arguments in tests that assert argument guards, and `Contains(null!)` for
  runtime-null collection elements, are allowed; never use `!` to hide a value that can actually be null at runtime.
- **Enum values are explicit only for a real sentinel**: zero is written out when `default(T)` is a state the code tests
  (`UpdateKind.Unknown = 0`); every other member stays implicit. Never invent a value to skip zero.
- **No XML doc comments on internal code**; XML docs are required on public API (library deviation).
- **No explanatory inline comments** unless the code cannot express the reason; docs carry conventions. Tests are the one
  exception: they label their `// Arrange`, `// Act` and `// Assert` sections, and a test labels only the sections it
  has.
- **Test classes read top-down as the suite**: tests first, then the private helpers that build their inputs; a nested
  helper type comes after the methods.
- **`var`** only when the type is obvious from the right-hand side.
- **Braces always**, even for one-line blocks.
- **Line length 120**, LF line endings, UTF-8.

### Library-specific style

- Public API is `sealed` unless inheritance is a designed extension point.
- Public types are documented; internal types are not part of the contract.
- **Constructors stay small**: more than six parameters, or more than two optional ones, means a builder or an options
  object. Use a builder when setup is staged (provider, host, transport) and an options object when it is pure data; the
  built type's constructor is internal and `Build()` validates. Static convenience factories are exempt.
- Async methods return `Task`/`ValueTask`; no `async void`.
- Exceptions are for exceptional conditions; dispatch failures are classified, not thrown to the loop.
- No public mutable static state.
- No `#pragma warning disable` without a linked issue and a comment.
- No `NotImplementedException` in shipped code; use `NotSupportedException` with a clear message if a path is
  intentionally unsupported.

## Testing strategy

### Test projects

| Project                    | Scope                                                                                                                         |
| -------------------------- | ----------------------------------------------------------------------------------------------------------------------------- |
| `Trivium.Tests`            | Unit: routing, dispatch, guards, middleware, context, arguments, helpers, dedup                                               |
| `Trivium.Analyzers.Tests`  | In-house analyzer diagnostics and code fixes                                                                                  |
| `Trivium.Generators.Tests` | Generator snapshots, incremental behavior, compile-time diagnostics, cost baseline                                            |
| `Trivium.Generators.Smoke` | Design-time compile and `dotnet publish` fixture for the generator                                                            |
| `Trivium.IntegrationTests` | Framework webhook, dedup and host lifecycle                                                                                   |
| `Trivium.Sample.Tests`     | Sample apps: PostgreSQL schema/repository, Redis dedup and outbound rate limiting backends, sample webhooks and AppHost smoke |

### Test architecture

- xunit.v3 on Microsoft.Testing.Platform only; no VSTest adapter, no `Microsoft.NET.Test.Sdk`, no Coverlet collector.
- Integration tests use the Aspire AppHost (`Aspire.Hosting.Testing`), one migrated template database, one cloned
  database per test.
- `Trivium.Testing` provides:
  - `FakeTelegramBotClient` capturing requests and returning configured responses;
  - `UpdateBuilder` for every `UpdateKind`, with realistic optional fields;
  - `TriviumTestHost`, created through `TriviumTestHostBuilder`, for in-process dispatch with DI and fake time;
  - `FakeTimeProvider` (from `Microsoft.Extensions.TimeProvider.Testing`);
  - the in-memory deduplicator from `Trivium.Deduplication` for deterministic ingress tests.
- Tests are deterministic: no `DateTime.Now`, no real network, no shared database state, no sleeps. Use `TimeProvider`
  and `TaskCompletionSource`/signals instead of delays.

### Coverage matrix

| Area                       | Required tests                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     |
| -------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Routing                    | Exact, prefix, longest prefix, boundary, case, mention, default, duplicate, ambiguous, no match                                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| Dispatch                   | One route, no route, multiple matches rejected, guard deny, ingress verdict, middleware order, cancellation, handler exception                                                                                                                                                                                                                                                                                                                                                                                                                                     |
| Actor/chat                 | Every update kind that has an actor/chat; null payload handling                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| Generator                  | Golden output, incremental cache, every diagnostic, fixes, 1,000-route perf and allocation baseline, design-time/publish smoke                                                                                                                                                                                                                                                                                                                                                                                                                                     |
| Callback data              | Round-trip, Unicode, max size, version mismatch, malformed, unknown fields                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         |
| Hosting                    | Start/stop, polling dispatch and retry policy, sequential backpressure, two bots, independent restart, read-only registry, bot context accessor, route scoping, command sync, health, fatal shutdown, graceful drain, log scopes, async-clean host path, config validation, polling verdict mapping                                                                                                                                                                                                                                                                |
| Webhook                    | Secret (correct/wrong/missing/empty/rotated), IP allowlist, content type, unknown bot, oversized, JSON depth, malformed, 200/409 verdict, SetWebhook payload, Replace fallback, same-URL idempotency, shutdown delete, GetWebhookInfo health, AfterEnqueue 200/503, ingress-once, graceful drain, handler failure 500, timeout 500, concurrency 503, Retry-After, queue-loss warning, sample E2E (WebApplicationFactory/TestServer), controllers host, route group, auth policy, rate limiting, OpenAPI document, health JSON per bot, dedup, duplicates, shutdown |
| Deduplication              | Contract tests shared by implementations; in-memory lease, expiry, abandon, capacity; dispatcher completion/abandon; webhook 200/409 mapping, enqueue-rejection abandon                                                                                                                                                                                                                                                                                                                                                                                            |
| Rate limiting              | Outbound limiter contract registration; in-memory aggregate/private-chat/group windows, queueing, cancellation, chat capacity; Redis shared backend windows                                                                                                                                                                                                                                                                                                                                                                                                        |
| Observability & resilience | Update activity tags, child spans, metric names/labels, dedup hits/misses, queue depth, Telegram decorator status, redaction, polling circuit breaker, retry configuration, outbound limiter windows/queueing/cancellation/shared backend, graceful degradation                                                                                                                                                                                                                                                                                                    |
| Persistence                | Sample migration: empty → migrate, repeat no-op, schema/index assertions, CLI path; store: typed/raw payloads, CAS race, parallel flows, chat scoping, purge by `updated_at`, cancellation; guard denies until state exists; Redis dedup: shared contract tests; AppHost health                                                                                                                                                                                                                                                                                    |
| Telegram coverage          | One test per update kind, golden JSON, drift check                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                 |
| AOT/trimming               | Trim analysis clean; reflection IL scan; generated code compiles                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   |
| Architecture               | Dependency direction; no forbidden references; public API snapshot                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                 |

### Architecture tests

- `Trivium` references `Telegram.Bot` only; not `Trivium.Hosting`, `Trivium.AspNetCore`, `Trivium.Deduplication`,
  ASP.NET Core or a database driver.
- `Trivium.Hosting` references `Trivium` only among Trivium projects.
- `Trivium.Deduplication` references `Trivium.Hosting` only among Trivium projects; no server client.
- `Trivium.RateLimiting` references `Trivium.Hosting` only among Trivium projects; no server client.
- `Trivium.AspNetCore` references `Trivium.Hosting` only among Trivium projects, plus ASP.NET Core; never
  `Trivium.Deduplication` or `Trivium.RateLimiting`.
- No framework project under `src` references Npgsql, Dapper, a database provider or a migration tool; the template
  content is generated application code and may include the optional PostgreSQL scaffold.
- No `MethodInfo.Invoke`/`DynamicInvoke`/`Activator.CreateInstance` in dispatch IL.
- No `async void`, fire-and-forget task creation or blocking waits in the `Trivium`/`Trivium.Hosting` path
  (IL/metadata scan).
- Public API snapshot: `Microsoft.CodeAnalysis.PublicApiAnalyzers` with `PublicAPI.Shipped.txt` and
  `PublicAPI.Unshipped.txt` in every packable library. An undeclared public symbol is `RS0016` and fails the build, so a
  public API change always carries an intentional snapshot update.

## CI gates

Every pull request runs:

1. `dotnet restore Trivium.slnx`
2. `dotnet format Trivium.slnx --verify-no-changes`
3. `dotnet build -c Release` (warnings as errors; includes the public API snapshot analyzer)
4. ReSharper inspections (`jb inspectcode --swea -e=INFO`, no issues at any severity; CI runs the same command and
   every finding must be fixed or suppressed with a reasoned comment)
5. `dotnet test` unit + generators + analyzers (includes the 1,000-route allocation baseline)
6. `bash scripts/smoke/generator.sh` (design-time compile, publish and run of the generator smoke app)
7. `dotnet pack` into `artifacts/` (README, icon, XML docs, symbols)
8. Docs build + link check + markdown lint (`.github/workflows/docs.yml`)
9. CodeQL (`.github/workflows/codeql.yml`), dependency review on pull requests
   (`.github/workflows/dependency-review.yml`), secret scanning
10. Integration tests (Aspire AppHost, Linux) — from M6, when the AppHost and containers exist
11. Trim analysis (`PublishTrimmed` sample build) — once a host sample exists (M3 onwards)

Release tags additionally run:

- full test matrix (Linux x64/arm64 where practical);
- package signing;
- NuGet trusted publishing with a protected environment and manual approval.

A red gate is never bypassed by merging with `--admin` or disabling the workflow. Fix the gate or revert.

## Packaging

| Concern      | Rule                                                                |
| ------------ | ------------------------------------------------------------------- |
| Versioning   | Git tags; `v1.0.0` at completion; no public preview releases        |
| Symbols      | `.snupkg` + SourceLink                                              |
| XML docs     | Included in every package                                           |
| README       | Per-package README, license, icon                                   |
| Metadata     | Repository URL, tags, description, `PackageLicenseExpression=MIT`   |
| API compat   | `Microsoft.DotNet.ApiCompat` against the previous published package |
| Signing      | Repository/author signing as available; verify before publish       |
| Dependencies | Minimum `Telegram.Bot 22.10.3.3`; no floating ranges                |
| Target       | `net10.0` only                                                      |
| Trimming     | `IsTrimmable=true`; trim analysis clean                             |
| AOT          | Design-clean; full validation deferred beyond 1.0                   |

## Security checklist

Run for every change that adds network, persistence or auth surface. The current sign-off, evidence and PII retention
policy live in the [security reference](../reference/security.md).

- [x] No secret is logged, traced, returned by health, or embedded in an exception.
- [x] Webhook secret is validated with a constant-time comparison; production cannot start without it.
- [x] Request body and JSON depth are limited.
- [x] Callback data is treated as untrusted; version, size and shape are validated.
- [x] Application SQL is parameterized; no dynamic concatenation.
- [x] Guards are opt-in, but a denied route never falls through to another route.
- [x] Per-bot isolation is enforced in every application store query.
- [x] PII is minimized; retention is documented; redaction is tested.
- [x] Rate limits/backpressure exist where an attacker can amplify work.
- [x] Dependency scans are clean (no high/critical).
- [x] Error responses do not reveal internals.
- [x] TLS is required for webhooks and, where the application uses one, database connections in production.

## Documentation gates

- Every public type/member has XML docs (`CS1591` is an error for public API).
- `docs/fundamental` describes how to build; `docs/reference` describes what exists; `docs/plan` describes why/when.
- A change that alters routing, hosting, persistence or coverage updates the matching doc in the same PR.
- Docs build (VitePress + DocFX) succeeds; links resolve; markdown lint passes.
- Code snippets in docs are compiled where practical (samples referenced by path).

## Definition of done

A change is done when:

- [ ] Behavior is implemented with tests (unit/integration/generator as applicable).
- [ ] Public API has XML docs and a snapshot update if intentional.
- [ ] No banned symbols, no new warnings, format clean.
- [ ] Cancellation and `TimeProvider` are used where relevant.
- [ ] Docs updated (fundamental/reference/plan).
- [ ] Security checklist applied if surface changed.
- [ ] CI green; no gate disabled.
- [ ] For a milestone: all exit criteria in the [roadmap](../plan/roadmap.md) are met.

## Deliberate deviations

| Typical application convention  | Trivium                                                   | Reason                                                |
| ------------------------------- | --------------------------------------------------------- | ----------------------------------------------------- |
| No XML docs / `CS1591` silenced | XML docs required on public API                           | Library consumers need IntelliSense and API reference |
| `FluentResult` everywhere       | Handlers return `Task`/`ValueTask`; no forced result type | A library must not impose an application result model |
| No ORM; explicit SQL            | The framework ships no data layer at all                  | Persistence and schema belong to the application      |
| Application-owned analyzers     | `TRIVIUM*` analyzers                                      | Same philosophy, different IDs                        |
| Single product app              | Multi-package library + apps                              | Package boundaries are the architecture               |
| Small constructors via builders | `TriviumDispatcher` keeps ten parameters (four optional)  | `AddTrivium` owns its composition in M3               |
