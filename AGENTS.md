# Trivium — Agent Guide

This is the working agreement for anyone (human or agent) changing this repository. Read it before the first edit.

> **Git is approval-gated — the single most important rule.** Never `commit`, `amend`, `push`, `push --force`, `tag`,
> rewrite history, or open/update/close/merge a pull request without an explicit, per-action "go" from the user.
> Approval for one change never authorizes the next. Do the work, run the gates, present the diff, and **stop**.

## What Trivium is

Trivium is a routing, dispatch and hosting framework for Telegram bots on .NET 10. It sits on top of
[Telegram.Bot](https://github.com/TelegramBots/Telegram.Bot) and owns the application layer: route tables, update
contexts, guards, middleware, multi-bot lifecycle, polling/webhook hosting, optional update deduplication and outbound
rate limiting.

It is **not** a Bot API wrapper, an ORM, an admin panel, a payment engine or a broadcast service. Telegram.Bot remains
the client; every Bot API method stays available through `ITelegramBotClient`.

**Status:** tracked only in the [roadmap](docs/plan/roadmap.md). There is no public release; 1.0 ships after every
milestone is complete.

## Read by task

The complete documentation index and canonical-source map is [docs/README.md](docs/README.md). Read the matching page
before editing:

| If you are…                                              | Read                                                                                                                                                                                   |
| -------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| changing routing, templates, guards or middleware        | [Routing](docs/fundamental/routing.md), [Diagnostics](docs/reference/diagnostics.md)                                                                                                   |
| changing attributes, signatures or route data            | [Handlers](docs/fundamental/handlers.md), [Generator](docs/fundamental/generator.md)                                                                                                   |
| changing hosting, polling, webhooks, multi-bot or DI     | [Hosting](docs/fundamental/hosting.md), [Architecture](docs/fundamental/architecture.md)                                                                                               |
| changing dedup, rate limiting, observability or security | [Deduplication](docs/reference/deduplication.md), [Resilience](docs/reference/resilience.md), [Observability](docs/reference/observability.md), [Security](docs/reference/security.md) |
| changing build, analyzers, CI, packaging or tests        | [Quality gates](docs/fundamental/quality.md), [Testing](docs/fundamental/testing.md), [Structure](docs/fundamental/structure.md)                                                       |
| planning scope or checking milestone status              | [Roadmap](docs/plan/roadmap.md)                                                                                                                                                        |
| changing packages, samples or templates                  | [Packages](docs/reference/packages.md), [Telegram coverage](docs/reference/telegram-coverage.md)                                                                                       |
| changing documentation                                   | [Docs index](docs/README.md), [Documentation system](#Documentation%20system)                                                                                                          |

## Hard invariants

These are the locked decisions; the full list with review rules is in the
[roadmap](docs/plan/roadmap.md#Locked%20decisions).

- .NET 10 only; `Telegram.Bot 22.10.5.2` / Bot API 10.5 baseline.
- Attribute-first handlers are the only route-authoring model; the generator emits the route table, invokers, DI
  registration. Zero runtime reflection in routing, dispatch and DI registration.
- Closed handler signature set; anything else is a diagnostic.
- `TriviumRouteTable` is the generator's compilation target and `Trivium.Testing`'s table type; it is data, not a second
  way to author routes.
- Deterministic routing: update kind → exact → most specific template → default → fallback. One handler per update;
  fan-out is not supported.
- A denied guard stops the route; it never falls back to another route, default route or unfiltered list.
- Core stores nothing: no schema, stores, migrations or state API. Persistence and authorization are application code.
- Ingress filters are core (`IUpdateIngressFilter`, `IngressOutcome`); dedup policy is `Trivium.Deduplication` with an
  in-memory default. Outbound rate limiting seam is `Trivium.Hosting`; policy is `Trivium.RateLimiting`. Shared
  backends are application code.
- Broadcast is application code: no framework broadcast helper or broadcast-specific API.
- Webhook secret validation is required; no durable outbox or distributed queue ships in 1.0.
- AOT/trimming-safe by design: keep reflection and trim hazards out of the runtime path; full Native AOT publish validation is not part of 1.0 and is not a committed post-1.0 deliverable.
- `TimeProvider` and `DateTimeOffset` for all time.
- Host configuration stays fluent (`AddBot`, `UsePolling`, `UseWebhook`, `UseWebhookManagement`, `WithToken`,
  `WithUsername`, `WithCommandSync`, `WithCommandLanguages`, `WithTooManyRequestsRetry`, `UseTestEnvironment`).

## Repository layout

```text
src/
  Trivium/                       core kernel
  Trivium.Deduplication/         dedup filter + in-memory default
  Trivium.RateLimiting/          outbound limiter + in-memory default
  Trivium.Hosting/               polling, DI, multi-bot, commands, health, logging
  Trivium.AspNetCore/            webhook host and JSON health endpoint
  Trivium.Generators/            source generator (netstandard2.0)
  Trivium.Generators.CodeFixes/  generator code fixes shipped in the generator package
  Trivium.OpenTelemetry/         instrumentation registration
  Trivium.Testing/               test harness
  Trivium.Templates/             dotnet new trivium-bot content
  analyzers/                     in-house Roslyn analyzers + code fixes
samples/                         AppHost + seven sample bots
site/                            Nuxt documentation site: Vue page components, diagrams, charts, compiled snippets
tests/                           unit, integration, sample, generator, analyzer and smoke tests
scripts/docs/                    docs link, anchor, freshness, site-link and structure tooling
scripts/smoke/                   generator design-time/publish smoke
docs/                            contributor, reference and plan documentation (see docs/README.md)
```

The package table is in [docs/reference/packages.md](docs/reference/packages.md); folder/namespace rules are in
[docs/fundamental/structure.md](docs/fundamental/structure.md).

## Build and gates

```bash
dotnet restore Trivium.slnx
dotnet build Trivium.slnx -c Release
dotnet test Trivium.slnx
dotnet format Trivium.slnx --verify-no-changes
dotnet pack Trivium.slnx -c Release -o artifacts
bash scripts/smoke/generator.sh

bun install
bun run docs:test
bun run docs:check
bun run docs:freshness
bun run docs:build
bun run docs:site-check
bun run format:md:check
```

- `TreatWarningsAsErrors=true`: a warning is a failed build.
- Run solution-wide ReSharper inspections before handoff:
  `dotnet jb inspectcode Trivium.slnx -o=inspect.xml -f=xml --no-build --swea -e=INFO --properties:Configuration=Release --properties:RunAnalyzers=false`.
  Lowest severity is required; hints and suggestions are findings. CI runs the same command.
- `AnalysisMode=Recommended` plus the in-house analyzers. Every rule is `none` or `warning`.
- Tests use `xunit.v3` + Microsoft.Testing.Platform only; no VSTest, `Microsoft.NET.Test.Sdk` or Coverlet.
- Sample persistence tests need Docker (Aspire AppHost); they are a pre-merge gate, not an edit-loop gate.
- `docs:check` fails on a dead relative link or a broken heading anchor; `docs:freshness` is advisory.
- Do not disable a gate, suppress a routing diagnostic, or merge with `--admin` to get green.

## C# conventions

The canonical list is in [Quality gates](docs/fundamental/quality.md#C%23%20style%20conventions). The high-frequency rules:

- Name every `CancellationToken` parameter and local `ct` (`TRIVSTYLE0001`); `_` when intentionally unused.
- Hoist awaited calls and calls/creation accesses into locals (`TRIVSTYLE0002`/`0005`/`0006`); put object initializers
  on their own line (`TRIVSTYLE0003`); blank line after multi-line statements (`TRIVSTYLE0004`).
- Block bodies for methods, lambdas and local functions; expression bodies only for properties.
- Name methods and local functions verb-first (`CreatePassKey`, `GetToday`); a noun-only name belongs to a property or
  a type.
- One public type per file, named after the type; file-scoped namespaces; no tuples anywhere — declare a named record or
  struct.
- Order fields, properties, constructors, then methods; group fields/properties by visibility and static/instance as
  described in quality.md; keep member groups contiguous and separated by blank lines.
- Namespaces name the part of the framework a type serves; folders mirror namespaces; identifiers are value objects.
- Avoid `!` on possibly-null values; use checks, pattern matching or nullable-flow attributes. Deliberate `null!` guard
  tests and `Contains(null!)` are allowed; never hide real nullability.
- Public API is `sealed` unless inheritance is a designed extension point; XML docs are mandatory on public API.
- No `DateTime.Now/UtcNow`, `Task.Result`, `Thread.Sleep`, `new HttpClient()`, `async void`, Newtonsoft.Json, reflection
  in dispatch, or `// ReSharper disable` in `src/`/`samples/`. `BannedSymbols.txt`, analyzers and IL scans enforce this.
- Line length 120; LF; UTF-8.

## Implementation rules

- **One update, one route.** Multiple matches are a configuration error; there is no fan-out. Compose handlers explicitly
  when one update has multiple concerns.
- **Fail at build or startup.** Duplicate routes, ambiguous templates, invalid handler signatures, missing secrets and
  invalid tokens never become per-update failures.
- **No guard fallback.** A denied route does not execute and does not fall through.
- **Dedup is an ingress filter, not a transport feature.** Polling, webhooks and in-process dispatch share
  `IUpdateIngressFilter` and `IngressOutcome`; `AddDeduplication()` enables it on every transport. The polling offset
  remains the primary acknowledgement.
- **Scopes per update.** Scoped services live and die with the update; no ambient static bot state.
- **Cancellation everywhere.** Transport, host shutdown and timeouts flow into the handler token. The handler token does
  not carry the webhook request's abort token: a transport timeout must not cancel work whose reply goes out through
  `ITelegramBotClient`.
- **No swallowed exceptions.** Classify them; `OperationCanceledException` is not an error.
- **No data layer in the framework.** Schema, migrations, stores and conversation state are application code; the
  PostgreSQL sample and template scaffold are the references.
- **Generated code is not public API.** Only attributes and runtime types are contracts.
- **The generator never references the kernel.** It mirrors rules and proves parity with a test that runs both copies
  side by side; a mirrored rule without a parity test is a bug.

## Documentation system

The docs are a repo-first, cross-linked knowledge base for agents and humans. `docs/README.md` is the complete index;
every managed doc under `docs/` must be listed there (enforced by `bun run docs:test`).

- **Root** — `README.md` (product orientation), this file (working agreement and task router), `CONTRIBUTING.md`,
  `SECURITY.md`.
- **Fundamental** — `docs/fundamental/*.md`: how the framework is designed and how we build it
  ([architecture](docs/fundamental/architecture.md), [routing](docs/fundamental/routing.md),
  [handlers](docs/fundamental/handlers.md), [generator](docs/fundamental/generator.md),
  [hosting](docs/fundamental/hosting.md), [structure](docs/fundamental/structure.md),
  [testing](docs/fundamental/testing.md), [quality](docs/fundamental/quality.md), [aot](docs/fundamental/aot.md)).
  Edit by hand when a rule or design actually changes.
- **Reference** — `docs/reference/*.md`: what exists and what is supported now
  ([packages](docs/reference/packages.md), [telegram coverage](docs/reference/telegram-coverage.md),
  [diagnostics](docs/reference/diagnostics.md), [deduplication](docs/reference/deduplication.md),
  [observability](docs/reference/observability.md), [resilience](docs/reference/resilience.md),
  [security](docs/reference/security.md)). Reference pages are present tense and as-built; no milestone diary.
- **Plan** — [`docs/plan/roadmap.md`](docs/plan/roadmap.md): locked decisions, global definition of done, condensed
  completed summary, remaining M9/M10 workstreams, deferred items and risks. Status lives here only.

**Site status:** the public documentation site is a Nuxt static site in `site/` (deployed by
`.github/workflows/deploy-docs.yml`). Its pages are Vue page components under `site/app/pages/` with shared styles,
diagrams and rendered observability charts; C# snippets are imported at build time from `site/snippets/`. The repo docs
under `docs/` are for agents and humans and are not consumed by the site; site content is not a copy of them. C# examples
live in `site/snippets/` and are compiled by `Trivium.slnx`; the docs workflow builds the Nuxt site with
`bun run docs:build` and runs the built-site link/anchor checker. DocFX/API reference is still a separate roadmap item.

**Cross-link convention:** internal guides under `docs/` open with `[← Back to AGENTS.md](../../AGENTS.md)` and a
`**Related:** …` line. Repo docs link only to repository files or published pages.

**Linking rules** (enforced by `bun run docs:check` in CI): links are relative Markdown with the `.md` extension — never
wikilinks (`[[Page]]`) and never a directory. **Anchors are surface-dependent.** In the vault — this file and
everything under `docs/` — an anchor uses the heading's literal text, `%20`-encoded (`#Locked%20design%20decisions`),
because Obsidian matches heading text, not GitHub's slugified ids. GitHub-only files (`README.md` and anything under a
dotfolder such as `.github/`) use the slug instead (`#build`). A heading that any doc links to must stay free of inline
code and brackets, whose encoded form does not reliably match.

**Frontmatter:** every guide under `docs/` carries `title`, `last_reviewed` (an ISO date) and — only where the mapping is
tight — `code_globs`, the repo-relative paths whose changes would invalidate the guide. `bun run docs:freshness` dates
each guide against its globs' last commit and prints a table; it is advisory because a glob match is a prompt to re-read
a guide, not proof it is wrong. `scripts/docs/markdown.ts` is the shared parser and has unit tests (`bun run docs:test`).

**Keeping docs current:** when a change adds or alters routing, hosting, persistence, diagnostics or Telegram coverage,
update the matching fundamental/reference/plan doc in the same change. Bump `last_reviewed` when you actually re-check a
guide against the code, not merely when you touch its prose.

**Editing locally in Obsidian** (optional, and nothing about it is committed): open the **repository root** as the vault
— `AGENTS.md` and `README.md` must stay there. Add build/code folders (`bin/`, `obj/`, `node_modules/`, `artifacts/`,
`TestResults/`, `src/`, `samples/`, `tests/`, `site/.nuxt/`, `site/.output/`, `site/.data/`), and `AnalyzerReleases.*.md` to excluded
files. Turn off wikilinks, use relative new links, and enable automatic link updates.

Other documentation rules:

- Every public type/member has XML docs. `CS1591` is an error.
- Do not add versioned release notes or preview plans: there is one release.
- Do not claim a feature or document exists before its implementation lands; reference pages describe what is built.

## Working agreement

1. Read [docs/plan/roadmap.md](docs/plan/roadmap.md) and the relevant fundamental/reference doc before editing.
2. Create a feature branch (`chore/…`, `feat/…`, `fix/…`, `docs/…`). Never work directly on `main`.
3. Make the smallest coherent change. Update tests and docs in the same slice.
4. Run `dotnet build`, `dotnet format --verify-no-changes`, ReSharper inspections, and the relevant tests/docs gates.
5. Present the diff and gate results. **Stop.** Do not commit, push, tag or open a PR without explicit approval.
6. After approval, commit with a Conventional Commit message; one logical change per PR.
