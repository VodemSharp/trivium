---
title: Quality gates
last_reviewed: 2026-12-25
code_globs:
  - .editorconfig
  - BannedSymbols.txt
  - Directory.Build.props
  - Directory.Build.targets
  - Directory.Packages.props
  - global.json
  - .github/workflows/**
  - site/**
  - src/analyzers/**
  - scripts/**
---

# Quality gates

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Roadmap](../plan/roadmap.md) · [Architecture](architecture.md) ·
[Testing](testing.md) · [Diagnostics](../reference/diagnostics.md) · [Security](../reference/security.md)

Trivium uses a strict build and review culture designed for a public library. The goal is binary: a rule is either off
or enforced; there is no advisory middle tier that everyone learns to ignore.

## Build system

| Concern      | Choice                                                                               |
| ------------ | ------------------------------------------------------------------------------------ |
| Solution     | `Trivium.slnx` (XML solution, no `.sln`)                                             |
| SDK          | .NET 10 (`global.json` pins `10.0.401`, `rollForward: latestFeature`)                |
| Target       | `net10.0` for libraries, samples and tests; `netstandard2.0` for generator/analyzers |
| Packages     | Central package management in `Directory.Packages.props`                             |
| Shared props | `Directory.Build.props`, `Directory.Build.targets`                                   |
| Warnings     | `TreatWarningsAsErrors=true`                                                         |
| Analysis     | `AnalysisMode=Recommended`, `EnforceCodeStyleInBuild=true`                           |
| Nullability  | `Nullable=enable` everywhere                                                         |
| Docs         | `GenerateDocumentationFile=true`; XML docs required on public API                    |
| AOT          | `IsAotCompatible=true`, `IsTrimmable=true`, `EnableTrimAnalyzer=true` per library    |
| Formatting   | `dotnet format` + `.editorconfig`; LF; UTF-8                                         |
| Tests        | xunit.v3 on Microsoft.Testing.Platform                                               |
| Containers   | Aspire AppHost (`Aspire.Hosting.Testing`)                                            |
| CI           | GitHub Actions                                                                       |

### `Directory.Build.props` (shape)

```xml
<Project>
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <LangVersion>latest</LangVersion>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
    <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
    <AnalysisMode>Recommended</AnalysisMode>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <Deterministic>true</Deterministic>
    <EmbedUntrackedSources>true</EmbedUntrackedSources>
    <ContinuousIntegrationBuild Condition="'$(CI)' == 'true'">true</ContinuousIntegrationBuild>
    <IsPackable>false</IsPackable>
    <VersionPrefix>1.0.0</VersionPrefix>
    <VersionSuffix>dev</VersionSuffix>
    <Version>$(VersionPrefix)-$(VersionSuffix)</Version>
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

`Directory.Build.targets` applies the in-house analyzers to every project except compiler-extension projects, their
tests and `Trivium.AppHost`, and applies the source generator to consuming projects except those projects and
`Trivium.Tests`. It also defines shared package metadata for packable
projects (`Authors`, MIT license, repository URL, README, icon, tags, symbols), and enables
`Microsoft.CodeAnalysis.PublicApiAnalyzers` for every packable library except `Trivium.Generators` and
`Trivium.Templates`.

### Commands

```bash
dotnet restore Trivium.slnx
dotnet build Trivium.slnx -c Release
dotnet test Trivium.slnx
dotnet format Trivium.slnx --verify-no-changes
dotnet pack Trivium.slnx -c Release -o artifacts
bash scripts/smoke/generator.sh
dotnet jb inspectcode Trivium.slnx -o=inspect.xml -f=xml --no-build --swea -e=INFO --properties:Configuration=Release --properties:RunAnalyzers=false

bun install
bun run docs:test
bun run docs:check
bun run docs:freshness
bun run docs:build
bun run docs:site-check
bun run format:md:check
```

Integration and sample persistence tests need Docker for the Aspire AppHost; they are a pre-merge gate, not an
edit-loop gate. Test layout and filtering are documented in [Testing](testing.md).

## Analyzer stack

| Source             | Role                                                               |
| ------------------ | ------------------------------------------------------------------ |
| Built-in `CA*`     | Recommended rules at warning; selected extras promoted             |
| IDE code style     | Naming, `var`, braces, file-scoped namespaces, one type per file   |
| Roslynator `RCS*`  | Selected defensive/formatting rules, deny-by-default               |
| AsyncFixer         | Unnecessary async, unawaited calls, nested tasks, `Task<T>`→`Task` |
| VSTHRD             | Async/threading correctness (`100/103/107/110/114`)                |
| xUnit analyzers    | Serializable theory data so every matrix row stays addressable     |
| BannedApi `RS0030` | Time, blocking, `HttpClient`, reflection, Newtonsoft               |
| In-house rules     | Shipped `TRIVIUM*` diagnostics; repository-only `TRIVSTYLE*` rules |

### ReSharper inspections

Selected solution-wide inspections are promoted to errors in `.editorconfig` (`MemberCanBePrivate` and
`UnusedMemberInSuper` today). Sources under `src/` and `samples/` carry no `// ReSharper disable` comments;
`ArchitectureTests.Sources_DoNotSuppressReSharperInspections` enforces it. When an inspection flags a public contract
member, exercise that member through its declared type in a test — for example read `Actor.Kind` through `Actor`, not
only through `UserActor` or `ChatActor`.

The solution-wide inspection command above treats hints and suggestions as findings too; fix each finding or suppress it
with a reasoned comment where the repository allows suppressions.

### Banned symbols

`BannedSymbols.txt` bans:

- `DateTime.Now`, `DateTime.Today`, `DateTime.UtcNow`, `DateTimeOffset.Now`, `DateTimeOffset.UtcNow`;
- `Task.Wait*`, `Task<T>.Result`, `ValueTask<T>.Result`, `TaskAwaiter.GetResult`;
- `Thread.Sleep`;
- `new HttpClient()`;
- `MethodBase.Invoke`, `MethodInfo.MakeGenericMethod`, `Type.MakeGenericType`, `Delegate.DynamicInvoke`,
  `Activator.CreateInstance(Type)`;
- `Newtonsoft.Json.JsonConvert` (`JsonSerializer` entry points are covered by the package ban policy).

`Console.WriteLine` in libraries is replaced by `ILogger`; `async void` is enforced by `VSTHRD100` and the host-path IL
scan.

### In-house analyzers

Repository-only analyzer rules live in `src/analyzers`. Consumer-facing diagnostics `TRIVIUM0001`–`TRIVIUM0017` come
from `Trivium.Generators` and are documented in the [diagnostics reference](../reference/diagnostics.md). House-style
analyzers apply to this repository's code only:

| ID              | Rule                                      |
| --------------- | ----------------------------------------- |
| `TRIVSTYLE0001` | `ct` naming for cancellation tokens       |
| `TRIVSTYLE0002` | Hoist awaited calls out of argument lists |
| `TRIVSTYLE0003` | Object initializer on its own line        |
| `TRIVSTYLE0004` | Blank line after a multi-line statement   |
| `TRIVSTYLE0005` | Hoist awaited calls out of conditions     |
| `TRIVSTYLE0006` | Hoist access on a call or creation result |

Each analyzer rule is either `none` or `warning`; these six are on, so a violation fails the build. A new rule joins the
family together with its fixes.

## C# style conventions

The canonical C# conventions are:

- **Cancellation tokens are named `ct`** — parameters and locals. Two or more tokens in one scope are exempt; `_` is
  allowed for intentionally unused tokens.
- **Hoist awaited calls** out of argument lists and conditions into locals.
- **Hoist access on a call or creation result** — never chain a property, field, index or member onto `Foo()`,
  `new Foo()`, `new T[n]` or `new[] { … }`.
- **Prefer block bodies** over expression-bodied methods, lambdas and local functions. Expression bodies are for
  properties.
- **One public type per file**, named after the type; file-scoped namespaces; `using` directives only where needed; no
  fully qualified names.
- **Members are named by what they do**: methods and local functions are verb-first (`ResolveMessageActor`,
  `CreateUserActor`); a noun-only name belongs to a property or a type.
- **Member ordering**: fields precede properties, properties precede constructors, and methods follow. Order field and
  property groups by visibility (`private`, `private protected`, `protected`, `internal`, `protected internal`,
  `public`). Within visibility, fields go `const`, `static readonly`, `static`, `readonly`, mutable; properties go
  `static` before instance. Keep each group contiguous and separate groups with a blank line. Methods are the exception
  to the visibility order: non-private methods precede private methods.
- **Put object initializers on their own line**; put a blank line after a multi-line statement and between adjacent
  multi-line member declarations (fields, properties, events). The member rule is a convention, not an analyzer rule: a
  multi-line member at the end of a data class or record needs no extra blank line before `}`.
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
- **Braces always**, even for one-line blocks; one public type per file; expression-bodied lambdas are off.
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
- No `#pragma warning disable` without a linked issue and a comment; no `// ReSharper disable` in `src/` or `samples/`.
- No `NotImplementedException` in shipped code; use `NotSupportedException` with a clear message if a path is
  intentionally unsupported.
- Generated code is deterministic and not public API; only attributes and runtime types are contracts.

## CI gates

Every pull request runs:

1. `dotnet restore Trivium.slnx`
2. `dotnet build Trivium.slnx --no-restore` (Debug)
3. `dotnet format Trivium.slnx --no-restore --verify-no-changes`
4. `dotnet build Trivium.slnx --no-restore --configuration Release` (warnings as errors; public API snapshot analyzer)
5. `dotnet tool restore` and ReSharper inspections (`jb inspectcode --swea -e=INFO`, zero issues at any severity)
6. `dotnet test Trivium.slnx --no-build --configuration Release` (all suites; integration/sample persistence use the
   Aspire AppHost and Docker on the Linux runner)
7. `bash scripts/smoke/generator.sh` (design-time compile, publish and run of the generator smoke app)
8. `dotnet pack Trivium.slnx --no-build --configuration Release --output artifacts` (README, icon, XML docs, symbols)
9. Docs workflow: markdown format, docs tooling tests, link/anchor check, freshness report, Nuxt typecheck/build and
   built-site link/anchor check; the solution build also compiles `site/snippets/Trivium.Docs.Snippets.csproj`
10. CodeQL (C#), dependency review on pull requests (fails on high severity) and GitGuardian secret scanning

A red gate is never bypassed by merging with `--admin` or disabling the workflow. Fix the gate or revert. Release tags
additionally run the M10 validation, signing and trusted publishing steps in the [roadmap](../plan/roadmap.md).

## Packaging

| Concern      | Rule                                                                               |
| ------------ | ---------------------------------------------------------------------------------- |
| Versioning   | `1.0.0-dev` during development; `v1.0.0` tag produces `1.0.0`; no preview releases |
| Symbols      | `.snupkg` + SourceLink                                                             |
| XML docs     | Included in every packable library                                                 |
| README       | Per-package README, license, icon                                                  |
| Metadata     | Repository URL, tags, description, `PackageLicenseExpression=MIT`                  |
| API surface  | `PublicApiAnalyzers` snapshot now; `Microsoft.DotNet.ApiCompat` planned for M10    |
| Signing      | Repository/author signing as available; verify before publish                      |
| Dependencies | Central pinned versions; minimum `Telegram.Bot 22.10.5.2`; no floating ranges      |
| Target       | `net10.0` only; generator/analyzers `netstandard2.0`                               |
| Trimming     | `IsTrimmable=true`; trim analysis clean on libraries                               |
| AOT          | Design-clean; full Native AOT validation deferred beyond 1.0                       |

## Security checklist

Run for every change that adds network, persistence or auth surface. Trust boundaries, framework guarantees,
application responsibilities and the PII retention policy live in the [security reference](../reference/security.md).

- [x] No secret is logged, traced, returned by health, or embedded in an exception.
- [x] Webhook secret is validated with a constant-time comparison; production cannot start without it.
- [x] Request body and JSON depth are limited.
- [x] Callback and widget query data are treated as untrusted; captured segments, size and shape are validated.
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
- `docs/fundamental` describes how to build; `docs/reference` describes what exists; `docs/plan` describes why/when;
  `docs/README.md` is the complete index and `AGENTS.md` is the agent entry point.
- A change that alters routing, hosting, persistence or coverage updates the matching doc in the same PR.
- `bun run docs:test` validates the docs parser, checks that every managed doc is listed in `docs/README.md`, and checks
  that every managed Markdown file outside sample folders is listed in `Trivium.slnx` (sample READMEs stay beside their
  projects).
- `bun run docs:check` verifies relative links and heading anchors; `bun run docs:freshness` reports stale guides.
- `bun run format:md:check` enforces Prettier formatting on all Markdown.
- `bun run docs:build` typechecks and builds the Nuxt static documentation site in `site/` into `site/.output/public`;
  `bun run docs:site-check` verifies internal links, assets and anchors in the built output under the `/trivium/` base
  path.
- Site pages are Vue components under `site/app/pages/`; they do not copy the repo docs. C# examples live in
  `site/snippets/**/*.cs`, are imported into pages at build time, and compile as part of `Trivium.slnx`.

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
| Application-owned analyzers     | `TRIVIUM*` analyzer diagnostics                           | Same philosophy, different IDs                        |
| Single product app              | Multi-package library + apps                              | Package boundaries are the architecture               |
