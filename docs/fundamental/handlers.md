---
title: Handlers
last_reviewed: 2026-12-19
code_globs:
  - src/Trivium/Routing/Attributes/**
  - src/Trivium/TriviumContext.cs
  - src/Trivium/Updates/**
  - tests/Trivium.Tests/Scenarios/Core/Routing/**
---

# Handlers

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Architecture](architecture.md) · [Routing](routing.md) · [Generator](generator.md) ·
[Diagnostics](../reference/diagnostics.md) · [Telegram coverage](../reference/telegram-coverage.md) ·
[Docs index](../README.md)

Attributes are the only route-authoring model. There is no delegate-based registration call: one authoring model means
one signature validator, one diagnostic set, and no alternative route registration path.

## Attributes

```csharp
[MessageCommand("/start")]
[CommandDescription("Start the bot")]
public static ValueTask Start(TriviumContext ctx, CancellationToken ct)
{
    return ctx.ReplyAsync("Hello!", ct);
}

[CallbackQuery("menu:settings")]
public static ValueTask Settings(TriviumContext ctx, SettingsCallback data, CancellationToken ct)
{
    return ctx.EditAsync($"Theme: {data.Theme}", ct);
}

[BotController]
public sealed class AdminController
{
    [MessageCommand("/grant")]
    [ModeratorOnly] // your guard attribute: derives from Attribute and implements IUpdateGuard
    public async ValueTask Grant(TriviumContext ctx, CommandArguments args, CancellationToken ct)
    {
        // ...
    }
}
```

`[ModeratorOnly]` is illustrative: Trivium ships no role model. The attribute is yours; it implements `IUpdateGuard`
and reads whatever principal your application already owns.

| Attribute                                                                      | Purpose                                                                                                                     |
| ------------------------------------------------------------------------------ | --------------------------------------------------------------------------------------------------------------------------- |
| `[UpdateHandler]`                                                              | Catch-all route when no kind is given                                                                                       |
| `[UpdateHandler(UpdateKind.X)]`                                                | Default route for that update kind                                                                                          |
| Kind attributes (`[MessageCommand]`, `[CallbackQuery]`, …)                     | Templated route for the fixed update kind; see [Telegram coverage](../reference/telegram-coverage.md)                       |
| `[BotController]`                                                              | Required on every class that declares handlers; controllers with instance handlers are registered in DI                     |
| `[ControllerLifetime(ServiceLifetime.X)]`                                      | Container lifetime for instance controllers; scoped by default; only valid with instance handlers                           |
| `[Bot("main")]`                                                                | Scopes the route to one bot name; method-level `[Bot]` replaces class-level; absence means every bot                        |
| `[CommandDescription("...")]`                                                  | Default or localized (`Language = "de"`) command description; repeatable                                                    |
| `[CommandOrder(n)]`, `[CommandHidden]`, `[CommandScope]`, `[CommandEphemeral]` | Command manifest metadata; see [Commands and localization](../reference/telegram-coverage.md#Commands%20and%20localization) |
| `[CallbackData]`                                                               | Marks a partial record/class for generated compact encoding and decoding                                                    |

Route attributes describe matching only. Command metadata lives on separate method-level attributes; metadata on a
handler without a command template produces `TRIVIUM0017`. A non-hidden command route without a default description
produces `TRIVIUM0010`.

Class-level guard attributes compose onto every handler in the class. The generator collects guard attributes from the
class and the method and stores them on the route; the dispatcher evaluates them after global guards. See
[Routing](routing.md#Guards%20and%20middleware).

Host configuration stays fluent: `AddBot`, `UsePolling`, `UseWebhook`, `UseWebhookManagement`, `WithToken`,
`WithUsername`, `WithCommandSync`, `WithCommandLanguages` and `WithTooManyRequestsRetry`.

## Supported signatures

| Parameter                                     | Allowed          | Notes                                         |
| --------------------------------------------- | ---------------- | --------------------------------------------- |
| `TriviumContext`                              | Yes, at most one | Optional                                      |
| Typed payload (`Message`, `CallbackQuery`, …) | Yes, at most one | Must match the update kind                    |
| `CancellationToken`                           | Yes, at most one | From transport, shutdown and optional timeout |
| `CommandArguments`                            | Yes, at most one | Parsed text tail                              |
| `[CallbackData]` payload                      | Yes, at most one | Callback routes only                          |
| Anything else                                 | No               | Compile-time diagnostic                       |

A second parameter in the same slot is a diagnostic (`TRIVIUM0005`; `TRIVIUM0012` for a second `CancellationToken`).
Return types follow the same closed-list rule: `Task`, `Task<T>`, `ValueTask` and `ValueTask<T>` are allowed; `void`,
`async void` and everything else produce `TRIVIUM0004`. Generic handler methods (`TRIVIUM0014`), inaccessible handler
types (`TRIVIUM0013`) and classes mixing static and instance handlers (`TRIVIUM0009`) are rejected.

Services are injected through the handler class constructor (instance handlers) or resolved from `ctx.Services`
(static handlers). Instance handlers live in the update's DI scope; scoped services live and die with the update.

The typed parameter is the update's primary payload; related objects come from the context, for example
`ctx.Envelope.Chat` or `ctx.Envelope.Update.CallbackQuery?.Message` for the message a callback was attached to. The payload type map is
in [Telegram coverage](../reference/telegram-coverage.md#Update%20types).

## Composition root and route table contract

The generator emits `Trivium.Generated.TriviumApplication` implementing `ITriviumApplication` when both the kernel and
`Trivium.Hosting` are referenced. It exposes static abstract members for:

- the route table (`CreateRouteTable`);
- the generated direct-call invoker (`CreateHandlerInvoker`);
- generated DI registrations (`RegisterServices`);
- per-bot commands (`GetCommands`) and the full command manifest (`GetCommandManifest`);
- the minimal `AllowedUpdates` list per bot (`GetAllowedUpdates`).

Applications register it once:

```csharp
builder.Services.AddTrivium<Trivium.Generated.TriviumApplication>((trivium, provider) =>
{
    trivium.AddBot("main", bot => bot.UsePolling().WithToken("100:secret"));
});
```

`AddTrivium` builds the table and invoker once, validates every route has a handler and every `[Bot]` scope names a
configured bot, registers generated controller services and stores bot options as singletons. No scanning or
reflection is involved. A missing or mismatched table fails at startup.

The table and its descriptors are public because generated code lives in the user's assembly. They are data, not a
second way to write handlers; `Trivium.Testing` populates the same types so tests can dispatch a small table without a
generator. See [Generator](generator.md) for the generated artifacts.

## Callback data

`[CallbackData]` marks a partial record or class as a typed callback payload. The generated serializer:

- derives compact wire keys from member names (a `JsonPropertyName` overrides it) and reserves a version field;
- encodes and decodes with manual `Utf8JsonWriter`/`JsonDocument` logic and no reflection or Newtonsoft.Json;
- enforces the 64-byte limit at runtime; oversized payloads throw `CallbackDataTooLargeException` with the encoded
  length;
- reports decode failures through `CallbackDataDecodeResult<T>` and `CallbackDataDecodeFailure`, distinguishing
  malformed data from an unsupported version.

A malformed callback payload does not crash the dispatcher. If the route table has a fallback route, the dispatcher
invokes it with a fallback context; guards and middleware are not re-run for that fallback. Otherwise the decode failure
reaches the error handler. Raw string callback paths remain first-class for small or static keyboards.

`CallbackDataAttribute.Version` is the schema version (default 1). Additive changes need no bump; rename or removal
that changes wire keys requires a version bump so old payloads fail as `UnsupportedVersion` instead of decoding into the
wrong shape. See [Diagnostics](../reference/diagnostics.md#Notes) for generator validation rules.

## Context helpers

`TriviumContext` exposes minimal reply helpers plus the bot client and update scope; the complete helper surface and
behavioral rules are documented in [Telegram coverage](../reference/telegram-coverage.md#Helper%20surface).
