# Trivium

<p align="center"><img src="assets/badge.svg" alt="Trivium" width="96" height="96"></p>

Trivium is a routing, dispatch and hosting framework for Telegram bots — for when `/start` isn't enough.

> **Status:** M0–M8 are complete; M9 documentation finalization is in progress. There is no public package; 1.0 ships
> after every milestone in the [roadmap](docs/plan/roadmap.md) is complete.

## What it provides

- **One update, one handler.** Exact match, most specific parameterized template, then default or fallback; no fan-out
  and no registration-order surprises.
- **Compiled, not reflected.** Attribute-first handlers become a route table, direct invokers, DI registrations and
  callback-data codecs; no reflection in the hot path.
- **Polling or webhooks.** First-class multi-bot hosting with per-bot routes, command manifests, transports and data
  partitions, plus secure ASP.NET Core webhook endpoints.
- **Your data stays yours.** No schema, stores or migrations in the framework; dedup and outbound rate limiting are
  optional packages with application-owned shared backends.
- **Production concerns included.** AOT/trimming-safe design, OpenTelemetry instrumentation, bounded retries,
  backpressure and a documented security model.
- **Coverage of current Telegram update types**, including business, reactions, boosts, paid media, guest mode, managed
  bots and subscriptions.

## Start here

| Doc                                                      | Contents                                                              |
| -------------------------------------------------------- | --------------------------------------------------------------------- |
| [Docs index](docs/README.md)                             | Complete documentation map and canonical sources                      |
| [AGENTS.md](AGENTS.md)                                   | Working agreement, task router, hard rules and gates                  |
| [Roadmap](docs/plan/roadmap.md)                          | Locked decisions, milestone status, remaining M9/M10 work and risks   |
| [Architecture](docs/fundamental/architecture.md)         | Package graph, runtime pipeline, update/context model, error handling |
| [Routing](docs/fundamental/routing.md)                   | Route model, matching precedence, guards and middleware               |
| [Handlers](docs/fundamental/handlers.md)                 | Attributes, signatures, callback data and the composition root        |
| [Hosting and transports](docs/fundamental/hosting.md)    | Registration, multi-bot, polling, webhooks, command sync and health   |
| [Packages](docs/reference/packages.md)                   | Package responsibilities, entry points and sample projects            |
| [Telegram coverage](docs/reference/telegram-coverage.md) | Update types, Bot API feature matrix, helpers and commands            |
| [Quality gates](docs/fundamental/quality.md)             | Build, analyzers, tests, CI, packaging and security checklist         |
| [Observability](docs/reference/observability.md)         | Activities, metrics, logs, redaction and sample queries               |
| [Resilience](docs/reference/resilience.md)               | Retry, rate limits, broadcast guidance, circuit breaker, backpressure |
| [Security](docs/reference/security.md)                   | Trust boundaries, guarantees, responsibilities and PII retention      |

## Build

```bash
dotnet restore Trivium.slnx
dotnet build Trivium.slnx -c Release
dotnet test Trivium.slnx
bun install && bun run docs:build && bun run docs:site-check
```

## Contributing

Read [CONTRIBUTING.md](CONTRIBUTING.md) and [AGENTS.md](AGENTS.md). Security issues go through
[SECURITY.md](SECURITY.md), never a public issue.

## License

MIT.
