---
title: Diagnostics reference
last_reviewed: 2026-12-17
code_globs:
  - src/Trivium.Generators/**
  - src/analyzers/**
---

# Diagnostics reference

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Source generator](../fundamental/architecture.md#Source%20generator) ·
[Roadmap](../plan/roadmap.md) · [In-house analyzers](../fundamental/quality.md#In-house%20analyzers)

Trivium diagnostics fall into two groups:

- **Compile-time diagnostics** from `Trivium.Generators` (routing, signatures, callback data).
- **House-style analyzers** (`TRIVSTYLE0001`–`TRIVSTYLE0006`) that keep this repository's code consistent with its own
  conventions, as part of the repository build.

> **Status:** all `TRIVIUM0001`–`TRIVIUM0018` ship with the generator and have a test and a documentation entry. Once
> 1.0 ships, an ID is a stable public identifier; removing or renaming it is a breaking change. The table is reviewed
> at each milestone that adds a diagnostic.

## Compile-time diagnostics

`TRIVIUM0006` and `TRIVIUM0010` ship with code fixes (`partial`, `[CommandDescription]`); the rest are manual fixes.

| ID            | Severity | Rule                                                                           | Typical fix                                                                                                                                      |
| ------------- | -------- | ------------------------------------------------------------------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------ |
| `TRIVIUM0001` | Error    | Duplicate route: same update kind, exact key and bot scope                     | Remove one route or change its text/path/bot scope                                                                                               |
| `TRIVIUM0002` | Error    | Ambiguous templates: two routes can match the same text with equal specificity | Make one template more specific or merge the handlers                                                                                            |
| `TRIVIUM0003` | Error    | Multiple default/catch-all routes for the same kind and bot                    | Keep one default; use guards/state for branching                                                                                                 |
| `TRIVIUM0004` | Error    | Unsupported handler return type                                                | Return `Task`, `Task<T>`, `ValueTask` or `ValueTask<T>`                                                                                          |
| `TRIVIUM0005` | Error    | Unsupported handler parameter                                                  | Use `TriviumContext`, the typed payload, `CancellationToken`, `CommandArguments` or `[CallbackData]`                                             |
| `TRIVIUM0006` | Error    | Invalid `[CallbackData]` type                                                  | Declare it partial and keep it a concrete, accessible, non-generic class or record                                                               |
| `TRIVIUM0007` | Warning  | Callback payload may exceed 64 bytes                                           | Shorten the literal callback text or capture the variable part                                                                                   |
| `TRIVIUM0008` | Error    | Route targets `UpdateKind.Unknown`                                             | Drop the kind to declare the catch-all, or name a real kind                                                                                      |
| `TRIVIUM0009` | Error    | Handler class mixes static and instance handlers                               | Make every handler in the class static, or every handler an instance method                                                                      |
| `TRIVIUM0010` | Warning  | Command route has no description and is not hidden                             | Add `[CommandDescription("...")]`, or mark the command `[CommandHidden]`                                                                         |
| `TRIVIUM0011` | Error    | `[Bot]` name is empty or invalid                                               | Use a non-empty, valid bot name; unknown names fail at startup                                                                                   |
| `TRIVIUM0012` | Error    | More than one `CancellationToken` parameter                                    | Remove the duplicate                                                                                                                             |
| `TRIVIUM0013` | Error    | Handler type is not accessible to generated code (private/nested/inaccessible) | Make the handler class and method `public` or `internal` and the containing type accessible                                                      |
| `TRIVIUM0014` | Error    | Handler method is generic                                                      | Remove the type parameters; the closed signature set has no generic handlers                                                                     |
| `TRIVIUM0015` | Error    | Invalid route template                                                         | Use non-empty segments, whole-segment captures and at least one literal segment                                                                  |
| `TRIVIUM0016` | Error    | Handler class is not a valid `[BotController]` controller                      | Mark every handler class; keep constructible controllers non-abstract and accessible; declare `[ControllerLifetime]` only with instance handlers |
| `TRIVIUM0017` | Warning  | Command metadata is set on a handler without a command template                | Remove the command metadata, or give the command a template                                                                                      |
| `TRIVIUM0018` | Error    | Invalid command metadata                                                       | Use a two-letter ISO 639-1 language once per language, a non-empty description, and a valid `BotCommandScopeType`                                |

### Notes

- `TRIVIUM0001`–`TRIVIUM0003` are the routing invariants. They are **errors**, not warnings: an ambiguous route table
  must never ship.
- `TRIVIUM0006` checks the shape a generated codec needs: partial, non-static, non-abstract, non-generic and accessible
  to generated code; a payload is a record with a primary constructor or a class with a parameterless constructor, each
  member is a string, boolean, integer or enum, and the declared version is at least 1.
- `TRIVIUM0007` is reported only for a payload that is fully literal, whose size the generator knows exactly; a
  template with captures is sized at runtime. The runtime encoder enforces the 64-byte limit regardless.
- `TRIVIUM0008` rejects `UpdateKind.Unknown`: the catch-all route is declared by omitting the kind, not by naming the
  unknown one.
- `TRIVIUM0010` applies only to command-like message templates: `Message`, `EditedMessage`, `BusinessMessage` and
  `EditedBusinessMessage`. Callback and inline-query routes are not advertised in the command manifest and produce no
  warning. A default `[CommandDescription]` is required unless the command has `[CommandHidden]`.
- `TRIVIUM0011` only validates the shape of the name. Whether the bot is declared in configuration is a **startup**
  concern (see below). A method-level `[Bot]` replaces the class-level scope, so only the names that apply to a handler
  are validated for it.
- `TRIVIUM0013` is resolved by making the handler (and its containing type) accessible to generated code. Generated
  code lives in the same assembly, so `internal` is sufficient unless the handler is nested in a private type.
- `TRIVIUM0016` covers the controller contract: every class that declares handlers is marked `[BotController]`; a marked
  class declares at least one handler; a controller with instance handlers must be non-abstract, non-generic and
  accessible; and `[ControllerLifetime]` appears only on a controller whose handlers are instance methods. Without the
  attribute the lifetime is `Scoped`.
- `TRIVIUM0017` fires when a handler sets command metadata attributes but has no command template route. The route is
  the kind's default route, which the manifest never advertises, so the metadata is ignored.
- `TRIVIUM0018` validates non-empty command descriptions, unique default and per-language descriptions, two-letter ISO
  639-1 language codes and defined `BotCommandScopeType` scope values.

## House-style analyzers (repository only)

| ID              | Severity | Rule                                                  | Typical fix                                      |
| --------------- | -------- | ----------------------------------------------------- | ------------------------------------------------ |
| `TRIVSTYLE0001` | Warning  | `CancellationToken` parameters/locals are named `ct`  | Rename; `_` is allowed when intentionally unused |
| `TRIVSTYLE0002` | Warning  | Awaited call is inlined as an argument or chained     | Assign it to a local first                       |
| `TRIVSTYLE0003` | Warning  | Object initializer must be on its own line            | Put `new Foo` and `{ ... }` on separate lines    |
| `TRIVSTYLE0004` | Warning  | Multi-line statement must be followed by a blank line | Insert a blank line                              |
| `TRIVSTYLE0005` | Warning  | Awaited call is inlined in a condition                | Assign it to a local, then branch on that local  |
| `TRIVSTYLE0006` | Warning  | Access is chained onto a call or creation result      | Assign the result to a local, then access it     |

These rules are the Trivium house-style family. All six are enabled as `warning` in `.editorconfig`, and
`TreatWarningsAsErrors` turns a violation into a build failure.

## Startup validation

These are not compiler diagnostics because they depend on runtime configuration:

| Check                                         | Behavior                                                  |
| --------------------------------------------- | --------------------------------------------------------- |
| Missing bot token                             | Startup error with the bot name, no token in the message  |
| Invalid/duplicate bot id                      | Startup error                                             |
| Username cannot be resolved                   | Startup error naming the bot; no token in the message     |
| Unknown `[Bot]` name in a route               | Startup error listing the route                           |
| Missing webhook secret in Production          | Startup error                                             |
| Webhook URL not HTTPS in Production           | Startup error                                             |
| Duplicate bot name                            | Startup error                                             |
| No transport configured                       | Startup error unless the bot is explicitly disabled       |
| Data access configured but migrations missing | Health check failure; startup warning or error per policy |
| Command sync failure                          | Logged; does not stop the bot or the other scopes         |
| Unresolvable handler service                  | Startup error (DI validation)                             |

Startup validation is part of the host, not the core, and runs before any transport starts.

## Suppression policy

- Do not suppress a routing diagnostic. Fix the route.
- Do not suppress `TRIVIUM0007`; shorten the payload or use a raw path.
- A style suppression requires a comment with the reason and, for non-trivial cases, a linked issue.
- `#pragma warning disable` is not allowed in generated code; the generator must emit clean code.

## Adding a diagnostic

1. Reserve the next `TRIVIUM*` ID in this table.
2. Add the analyzer/generator rule and a unit test for the diagnostic and (if applicable) the code fix.
3. Add it to [in-house analyzers](../fundamental/quality.md#In-house%20analyzers) if it is a house-style rule.
4. Document the severity, message and fix here.
5. If it is a new routing invariant, add a regression test to the routing matrix.
