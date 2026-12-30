# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

Primary: .NET developers evaluating Trivium for a new or growing Telegram bot, and developers already using Trivium
who need task recipes and production runbooks. They read on desktop and mobile, often while coding, and value precise
explanations, runnable examples and fast lookup over marketing copy.

Confirmed audience direction (2026-12-20): balanced landing page and documentation — a convincing entry point for
evaluators with equally strong documentation for existing users.

## Product Purpose

Trivium is a routing, dispatch and hosting framework for Telegram bots on .NET. This site is its human-first
documentation: it explains the deterministic pipeline, gets a reader from an empty folder to a running polling or
webhook bot, provides copy-ready recipes for common bot tasks, and documents production operations.

Success means an evaluator understands the mechanism and value from the first viewport, and a developer can find and
follow the right concept, quickstart, recipe or runbook without friction.

## Positioning

Trivium owns the application layer around Telegram.Bot: deterministic routing where one update lands on exactly one
handler, attribute-first handlers compiled at build time into route tables, invokers and DI registrations, optional
deduplication and rate limiting, and application-owned persistence. It is not a Bot API wrapper, ORM,
admin panel, payment engine or broadcast service.

## Operating Context

Readers use the site alongside the repository, samples and editor: reading a concept, copying a snippet, following a
quickstart, or checking an operational runbook during deployment and incident work. Code, tables, diagrams and exact
configuration values are primary content. The site is static, deployed to GitHub Pages under the `/trivium/` base path.
Repository Markdown under `docs/` remains the canonical contributor and agent documentation and is not consumed by the
site.

## Capabilities and Constraints

- Nuxt static site in `site/` with Vue page components under `site/app/pages/`; 21 documentation pages across
  Concepts, Quickstart, Cookbook and Operations, plus a landing page and 404 page.
- Existing capabilities to preserve: routes and slugs, base path `/trivium/`, light/dark theme toggle, mobile navigation,
  sidebar tree, on-page table of contents, breadcrumbs, previous/next pager, copy-code buttons, SVG diagrams and
  observability charts with data tables and PromQL.
- C# examples are real compiled code through `site/snippets/Trivium.Docs.Snippets.csproj` in `Trivium.slnx`.
- Built-site link and anchor checking runs through `scripts/docs/check-site.ts`; docs tests and formatting checks are
  repository gates.
- Status is pre-1.0: M0–M8 are complete, M9 documentation is in progress, and there is no public package yet. Do not
  claim a public release, published packages, customers, benchmarks or pricing.
- Confirmed redesign direction (2026-12-20): keep the Trivium name and existing logo mark; freely replace palette,
  typography, layout and components across the full site.
- Existing accessibility affordances to preserve: semantic landmarks, skip link, visible focus, reduced-motion handling,
  keyboard-accessible controls and readable contrast in both themes.

## Brand Commitments

- Name: Trivium.
- Existing logo mark: `site/public/logo.svg` and `site/public/mark.svg` (dark slate circle, paper plane, subtle grid) —
  keep the mark.
- Voice: direct, precise, technical, honest about project status; no hype.

## Evidence on Hand

- Vue pages: `site/app/pages/` — concepts (pipeline, routing, hosting), polling and webhook quickstarts, eight cookbook
  recipes, operations runbooks including observability.
- Compiled snippets: `site/snippets/**/*.cs` (imported into pages and highlighted at build time).
- Diagrams: `site/app/components/content/PipelineDiagram.vue`, `RoutingDiagram.vue`, `TraceWaterfall.vue`.
- Charts and sample telemetry data: `site/app/components/content/ObservabilityDashboard.vue`.
- Logo assets: `site/public/logo.svg`, `site/public/mark.svg`.
- Canonical product facts: `README.md`, `docs/fundamental/*`, `docs/reference/*`, `docs/plan/roadmap.md`.
- Absent (do not fabricate): customer logos, testimonials, case studies, benchmarks, pricing, public package links.

## Product Principles

1. **Demonstrate the mechanism.** Show deterministic routing, compile-time generation and the single ingress pipeline in
   the interface itself; do not rely on generic feature cards.
2. **Serve reading first.** The frame can carry a distinct visual world, but the reading column, code, tables and
   diagrams stay calm, legible and at a comfortable measure in both themes.
3. **One system, no seams.** Landing, docs shell, prose, callouts, diagrams and charts share one token-driven visual
   language.
4. **Precision over hype.** Every claim matches the repository; status stays honest; examples are real compiled code.
5. **Preserve the product truth.** Content, routes, slugs, snippets, navigation affordances and accessibility survive
   redesigns intact.
