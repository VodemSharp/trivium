---
title: AOT and trimming
last_reviewed: 2026-12-19
code_globs:
  - src/**/*.csproj
  - BannedSymbols.txt
  - src/Trivium.Generators/**
  - tests/Trivium.Tests/Scenarios/Architecture/ReflectionScanTests.cs
  - tests/Trivium.Tests/Scenarios/Architecture/HostPathScanTests.cs
---

# AOT and trimming

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Architecture](architecture.md) · [Generator](generator.md) · [Quality gates](quality.md) ·
[Test architecture](testing.md) · [Docs index](../README.md)

AOT/trimming-safe design is a code-discipline rule: it keeps reflection and trim-hostile patterns out of routing,
dispatch and callback processing, makes dependencies explicit and reduces startup work. It is not a promise that
Trivium ships Native AOT binaries. Full Native AOT publish validation is not part of 1.0 and is not a committed
post-1.0 deliverable.

## Rules

- No reflection in routing, dispatch, callback-data codecs or DI registration: no `MethodInfo.Invoke`,
  `Delegate.DynamicInvoke`, `Activator.CreateInstance`, `MakeGenericType`, runtime expression compilation or `dynamic`.
  `BannedSymbols.txt` and the analyzers enforce common cases; `ReflectionScanTests` scans the `Trivium` assembly IL.
- Attributes and the incremental source generator produce direct call sites, an immutable route table, explicit DI
  registrations and manual callback-data serialization.
- Callback data uses manual `Utf8JsonWriter`/`JsonDocument` code; no source-generated `JsonSerializerContext` is
  required for Trivium-owned payloads. Webhook deserialization uses Telegram.Bot's source-generated
  `JsonBotSerializerContext`.
- Trimmer annotations and trim analyzers are enabled on every packable framework library:
  `IsAotCompatible=true`, `IsTrimmable=true`, `EnableTrimAnalyzer=true`.
- Generated code avoids reflection APIs; `AotSafetyTests` guards the emitters.
- No `async void`, blocking waits or runtime type lookups on the dispatch path (`HostPathScanTests`).
- Advanced Bot API options stay on `ITelegramBotClient`; no reflection-based dynamic call layer is added around them.

## Current validation

- Library builds run with trim analyzers enabled and warning-free.
- Reflection and host-path IL scans run in `Trivium.Tests`.
- Generator smoke (`scripts/smoke/generator.sh`) covers a design-time pass and a framework-dependent `dotnet publish`.
- Pending follow-ups tracked in the [roadmap](../plan/roadmap.md): a `PublishTrimmed=true` publish check for a sample app
  and a sample-level IL scan. Full Native AOT publishing remains out of scope unless explicitly reconsidered.
