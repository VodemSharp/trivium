---
title: Documentation index
last_reviewed: 2026-12-25
---

# Trivium documentation index

[← Back to AGENTS.md](../AGENTS.md)

**Related:** [Roadmap](plan/roadmap.md) · [Architecture](fundamental/architecture.md) ·
[Packages](reference/packages.md) · [Quality gates](fundamental/quality.md) · [Security](reference/security.md)

This directory is the repository documentation for agents and humans. It is the canonical index: if a fact is repeated
elsewhere, the page named here wins. Milestone status lives only in the [roadmap](plan/roadmap.md).

## How the docs are organized

- **Fundamental** pages are contributor/agent design and engineering docs: why the framework is shaped this way and
  how we change, test, build and ship it. They are not consumer API manuals.
- **Reference** pages are as-built public and operational contracts: what exists, exact names, options, defaults and
  behavioral guarantees. They are written in present tense and contain no contributor build rules.
- When a topic spans both, the reference page owns exact behavior and the fundamental page owns design rationale and
  conventions, linking to the reference page instead of copying it.
- **Plan** owns milestone status and remaining scope; **Root** files own orientation, working agreement and reporting.

## Start here by question

| Question                                                          | Read                                                      |
| ----------------------------------------------------------------- | --------------------------------------------------------- |
| What are the agent rules and build gates?                         | [AGENTS.md](../AGENTS.md)                                 |
| What is the product and where do I begin?                         | [README.md](../README.md)                                 |
| How do I contribute and run the gates?                            | [CONTRIBUTING.md](../CONTRIBUTING.md)                     |
| How is the pipeline, package graph and error model structured?    | [Architecture](fundamental/architecture.md)               |
| How do routes, templates, guards and middleware work?             | [Routing](fundamental/routing.md)                         |
| How do I write handlers, attributes and route templates?          | [Handlers](fundamental/handlers.md)                       |
| What does the source generator emit and validate?                 | [Source generator](fundamental/generator.md)              |
| How do I host polling, webhooks, multi-bot, commands and health?  | [Hosting and transports](fundamental/hosting.md)          |
| Which packages exist and what may depend on what?                 | [Packages and repository projects](reference/packages.md) |
| Where does a new type, folder or test go?                         | [Project structure](fundamental/structure.md)             |
| How are tests organized and what must they cover?                 | [Testing](fundamental/testing.md)                         |
| Which build, analyzer, style, CI and packaging rules apply?       | [Quality gates](fundamental/quality.md)                   |
| How do we keep code AOT/trimming-safe?                            | [AOT and trimming](fundamental/aot.md)                    |
| What diagnostics and startup checks exist?                        | [Diagnostics](reference/diagnostics.md)                   |
| How is deduplication designed and configured?                     | [Deduplication](reference/deduplication.md)               |
| How do retries, rate limits, backpressure and scaling work?       | [Resilience](reference/resilience.md)                     |
| What traces, metrics, logs and dashboard queries exist?           | [Observability](reference/observability.md)               |
| What are the security boundaries, guarantees and retention rules? | [Security](reference/security.md)                         |
| Which update types and Bot API features are supported?            | [Telegram coverage](reference/telegram-coverage.md)       |
| What is completed, current and planned next?                      | [Roadmap](plan/roadmap.md)                                |

## Document map

| Path                                                             | Tier        | Audience            | Purpose                                                                 |
| ---------------------------------------------------------------- | ----------- | ------------------- | ----------------------------------------------------------------------- |
| [AGENTS.md](../AGENTS.md)                                        | Root        | Agents, humans      | Working agreement, task router, hard rules, gates, doc rules            |
| [README.md](../README.md)                                        | Root        | Humans              | Product overview and orientation                                        |
| [CONTRIBUTING.md](../CONTRIBUTING.md)                            | Root        | Human contributors  | Setup, branches, PR gates and conventions                               |
| [SECURITY.md](../SECURITY.md)                                    | Root        | Humans              | Vulnerability reporting and security scope                              |
| `site/app/pages/`                                                | Site        | Site visitors       | Vue page components: concepts, quickstarts, cookbook, operations        |
| [fundamental/architecture.md](fundamental/architecture.md)       | Fundamental | Contributors/agents | Goals, package graph, pipeline, update/context model, error handling    |
| [fundamental/routing.md](fundamental/routing.md)                 | Fundamental | Contributors/agents | Route model, templates, matching precedence, guards, middleware         |
| [fundamental/handlers.md](fundamental/handlers.md)               | Fundamental | Contributors/agents | Attributes, signatures, composition root, route data                    |
| [fundamental/generator.md](fundamental/generator.md)             | Fundamental | Contributors/agents | Generator inputs, outputs, mirrored rules, validation and quality       |
| [fundamental/hosting.md](fundamental/hosting.md)                 | Fundamental | Contributors/agents | Registration, multi-bot, polling, webhooks, commands, health, logging   |
| [fundamental/structure.md](fundamental/structure.md)             | Fundamental | Contributors/agents | Namespace/folder rules, layout, new-type placement, test layout         |
| [fundamental/testing.md](fundamental/testing.md)                 | Fundamental | Contributors/agents | Test projects, architecture, coverage matrix, architecture tests        |
| [fundamental/quality.md](fundamental/quality.md)                 | Fundamental | Contributors/agents | Build system, analyzers, C# style, CI, packaging, checklists, DoD       |
| [fundamental/aot.md](fundamental/aot.md)                         | Fundamental | Contributors/agents | Reflection/trimming discipline and current validation                   |
| [reference/packages.md](reference/packages.md)                   | Reference   | Consumers/agents    | Package responsibilities, entry points, dependencies and app projects   |
| [reference/telegram-coverage.md](reference/telegram-coverage.md) | Reference   | Consumers/agents    | Update types, Bot API feature matrix, helpers, commands, coverage tests |
| [reference/diagnostics.md](reference/diagnostics.md)             | Reference   | Consumers/agents    | `TRIVIUM*` diagnostics, `TRIVSTYLE*` rules, startup validation          |
| [reference/deduplication.md](reference/deduplication.md)         | Reference   | Consumers/agents    | Ingress filters, dedup semantics, in-memory default, shared backend     |
| [reference/observability.md](reference/observability.md)         | Reference   | Consumers/agents    | Registration, activities, metrics, logs, queries, redaction tests       |
| [reference/resilience.md](reference/resilience.md)               | Reference   | Consumers/agents    | Telegram retry, rate limits, broadcast guidance, backoff, scaling       |
| [reference/security.md](reference/security.md)                   | Reference   | Consumers/agents    | Trust boundaries, guarantees, app responsibilities, PII retention       |
| [plan/roadmap.md](plan/roadmap.md)                               | Plan        | Maintainers/agents  | Locked decisions, DoD, completed summary, remaining M9/M10, risks       |

## Canonical sources of truth

| Fact                                                     | Canonical home                                                                                                      |
| -------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| Current milestone status, remaining work, deferred scope | [Roadmap](plan/roadmap.md)                                                                                          |
| Agent workflow, hard invariants and gate commands        | [AGENTS.md](../AGENTS.md)                                                                                           |
| Package IDs, entry points and dependency direction       | [Packages](reference/packages.md) + [Architecture](fundamental/architecture.md)                                     |
| Runtime pipeline, routing and handler contracts          | [Architecture](fundamental/architecture.md), [Routing](fundamental/routing.md), [Handlers](fundamental/handlers.md) |
| Hosting/transports and operational behavior              | [Hosting](fundamental/hosting.md)                                                                                   |
| Build, analyzer, style, CI and packaging rules           | [Quality gates](fundamental/quality.md)                                                                             |
| Test projects, coverage matrix and architecture checks   | [Testing](fundamental/testing.md)                                                                                   |
| Traces, metrics, logs and redaction                      | [Observability](reference/observability.md)                                                                         |
| Retry, rate limiting, backpressure and scaling           | [Resilience](reference/resilience.md)                                                                               |
| Security boundaries, guarantees and retention            | [Security](reference/security.md)                                                                                   |
| Update-kind and Bot API support                          | [Telegram coverage](reference/telegram-coverage.md)                                                                 |

## Documentation conventions

- Repo docs under `docs/` use Obsidian-compatible literal heading anchors (`%20`), because these pages are read in the
  repository and optionally in Obsidian; GitHub-only files such as root `README.md` use GitHub slugs.
- Every guide under `docs/` is listed in this index, and every managed Markdown file outside sample folders is listed in
  `Trivium.slnx`; sample READMEs stay beside their projects instead of the solution. `bun run docs:test` enforces both
  lists.
- Every guide under `docs/` carries `title`, `last_reviewed` and, where the mapping is tight, `code_globs` in frontmatter.
- Links are relative Markdown with the `.md` extension; never wikilinks or directory links.
- The full writing, linking and freshness rules live in [AGENTS.md](../AGENTS.md#Documentation%20system).
- The public documentation site is a Nuxt SSG project in `site/`. Its pages are Vue components under
  `site/app/pages/` with diagrams, charts and compiled snippets; they do not consume these repository docs.
  `bun run docs:build` typechecks and builds the static site into `site/.output/public`, `bun run docs:site-check`
  validates built internal links and anchors, and `site/snippets/Trivium.Docs.Snippets.csproj` compiles the C# examples
  imported into site pages.
