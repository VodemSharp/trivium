# Trivium polling sample

A console host that polls Telegram with Trivium's generated route table and demonstrates attributes, groups, guards
and typed command arguments.

## What it demonstrates

- `Host.CreateApplicationBuilder` with `AddTrivium<TriviumApplication>` and `UsePolling`.
- Attribute-only routing: `[BotController]`, `[MessageCommand]`, `[CommandDescription]`, `[CommandGroup]` and
  `[OwnerOnly]`.
- A custom `IUpdateGuard` attribute (`OwnerOnlyAttribute`) that resolves `SampleOptions` from the update scope and
  denies every route on the guarded controller for anyone except the configured owner.
- Template captures and `CommandArguments`: `/repeat 2 "hello world"` captures `count` and parses the quoted tail.

## Commands

| Command                | Behavior                                                          |
| ---------------------- | ----------------------------------------------------------------- |
| `/start`               | Replies with the sample greeting.                                 |
| `/echo <text>`         | Replies with the raw trimmed tail.                                |
| `/repeat <1-5> <text>` | Repeats the quote-aware message on separate lines.                |
| `/admin`               | Guarded admin group reply; only the configured owner receives it. |
| `/status`              | Guarded admin group status with the bot name and username.        |

## Run locally

Polling needs a real Telegram bot token. `appsettings.Development.json` contains local placeholders
(`100:local-token`, username `polling_sample_bot`, owner `1`) so the project builds and tests run without secrets.
Set the real values with environment variables or user-secrets:

```bash
dotnet user-secrets set "Telegram:Token" "123456:real-token" --project samples/Trivium.Sample.Polling
dotnet user-secrets set "Telegram:Username" "my_bot" --project samples/Trivium.Sample.Polling
dotnet user-secrets set "Telegram:OwnerUserId" "123456789" --project samples/Trivium.Sample.Polling
dotnet run --project samples/Trivium.Sample.Polling
```

Environment variables work the same way:

```bash
Telegram__Token="123456:real-token" \
Telegram__Username="my_bot" \
Telegram__OwnerUserId="123456789" \
dotnet run --project samples/Trivium.Sample.Polling
```

The placeholder token is rejected by Telegram; the polling circuit breaker opens after three consecutive `401`
responses and asks the host to shut down. See [the resilience reference](../../docs/reference/resilience.md).

The host logs startup, bot identity and graceful shutdown through the standard logging pipeline. Stop it with Ctrl+C
to drain the in-flight update.

`tests/Trivium.Sample.Tests/Polling/PollingSampleTests.cs` drives the generated routes with `FakeTelegramBotClient`
without network access.
