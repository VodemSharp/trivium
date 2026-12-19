---
title: Source generator
last_reviewed: 2026-12-19
code_globs:
  - src/Trivium.Generators/**
  - src/Trivium.Generators.CodeFixes/**
  - tests/Trivium.Generators.Tests/**
  - tests/Trivium.Generators.Smoke/**
---

# Source generator

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Architecture](architecture.md) · [Handlers](handlers.md) · [Routing](routing.md) ·
[Diagnostics](../reference/diagnostics.md) · [Quality gates](quality.md) · [Docs index](../README.md)

`Trivium.Generators` is an incremental Roslyn source generator shipped as a compiler analyzer package. It turns
attribute-first handlers into the immutable runtime artifacts `Trivium.Hosting` consumes.

## Inputs

- Methods and classes annotated with update attributes (`[UpdateHandler]` hierarchy and kind-specific attributes).
- `[BotController]`, `[ControllerLifetime]`, `[Bot]` and application guard attributes (attributes implementing
  `IUpdateGuard`).
- Command metadata attributes on handler methods.
- `[CallbackData]` partial types.

There is no partial-class hook for hand-written registrations: the attribute set is the complete input. The generator
targets `netstandard2.0`, is loaded as a compiler analyzer, and never references the kernel or
`Microsoft.CodeAnalysis.Workspaces`. Code fixes live in `Trivium.Generators.CodeFixes`, reference Roslyn Workspaces and
ship inside the generator package; the build-order project reference is not a compile dependency.

## Outputs

| Generated file                       | Contents                                                                                  | Emitted when               |
| ------------------------------------ | ----------------------------------------------------------------------------------------- | -------------------------- |
| `TriviumRouteTable.g.cs`             | Provider that builds the route table from declared routes, defaults and metadata          | Kernel is referenced       |
| `TriviumHandlerInvoker.g.cs`         | Direct method-group calls or instance handlers resolved from DI                           | Kernel is referenced       |
| `TriviumServiceMap.g.cs`             | Controller DI registrations with declared lifetimes                                       | Kernel is referenced       |
| `TriviumCommandManifest.g.cs`        | Per-bot manifest entries with command, description, scope, language, hidden and ephemeral | Kernel is referenced       |
| `TriviumCallbackDataSerializer.g.cs` | Manual JSON encode/decode for valid `[CallbackData]` types                                | Kernel + callback types    |
| `TriviumAllowedUpdateSet.g.cs`       | Per-bot minimal `AllowedUpdates` set from routed kinds                                    | Kernel is referenced       |
| `TriviumApplication.g.cs`            | Composition root implementing `ITriviumApplication`                                       | Kernel + `Trivium.Hosting` |

Generated type names are singular and describe the artifact they own (`TriviumRouteTable`, `TriviumServiceMap`,
`TriviumCommandManifest`), never plural container classes. Generated files carry `[GeneratedCode]` and deterministic
output: stable ordering, no timestamps and no machine paths. The exact surface is guarded by snapshot, contract and
emission tests in `tests/Trivium.Generators.Tests`.

## Mirrored rules

The generator cannot reference the kernel: it is a `netstandard2.0` compiler extension and the compiler loads it in
hosts that also run on .NET Framework. Rules it must reach at build time are mirrored inside `Trivium.Generators`:

- route-template parsing, overlap detection and canonical keys;
- `UpdateKind` values and payload type mappings;
- attribute member names and route/command metadata.

A mirrored rule is trusted only when a parity test runs the same cases through the kernel's own constructors and table;
`RouteTemplateTests` and `MetadataTests` are those oracles. A mirrored rule without one is a bug. When changing a
kernel rule, update the generator copy and the parity cases together.

## Validation and diagnostics

The generator is the only signature and route validator. It reports `TRIVIUM0001`–`TRIVIUM0018`; the full table,
severity, notes and typical fixes are in [Diagnostics](../reference/diagnostics.md#Compile-time%20diagnostics). Code
fixes ship for `TRIVIUM0006` (add `partial`) and `TRIVIUM0010` (add `[CommandDescription]`).

Notable behavior:

- `[UpdateHandler]` without a kind is the single fallback route; `[UpdateHandler(kind)]` is the kind's default route;
  naming `UpdateKind.Unknown` is `TRIVIUM0008`.
- Route conflicts are reported both by generator diagnostics and by `TriviumRouteTable.Create` at startup.
- Invalid handler shapes, accessibility, generic methods, controller contracts and callback payloads are compile-time
  errors, not per-update failures.
- Generated code uses direct calls, manual callback serialization and explicit registrations; it contains no reflection,
  `Activator.CreateInstance` or runtime generic construction. `AotSafetyTests` guards the emitted code.

## Quality and performance

- Incremental generator only (`IIncrementalGenerator`) with equatable models; `IncrementalCacheTests` verifies unrelated
  edits do not regenerate.
- Snapshot tests cover whole generated files; diagnostic approval tests assert severity, message and span.
- A synthetic 1,000-route project checks the generation ceiling and an allocation baseline; `GenerationBaselineTests`
  fails above the 20% regression budget.
- `tests/Trivium.Generators.Smoke` is a design-time and framework-dependent publish fixture run by
  `bash scripts/smoke/generator.sh` in CI.
- Generated code is not public API. Only attributes and runtime types are contracts.
