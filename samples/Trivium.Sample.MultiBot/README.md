# Trivium multi-bot sample

A console host that runs two polling bots in one process with Trivium's generated route table, per-bot route scopes
and per-bot command manifests.

## What it demonstrates

- One `AddTrivium<TriviumApplication>` registration with two bots, `support` and `shop`, each with its own keyed
  client and dispatcher.
- Class-level `[Bot("support")]` and `[Bot("shop")]` route scopes. Both bots declare `/start`, and each receives its
  own reply.
- A shared `[BotController]` without `[Bot]` whose `/help` route runs for both bots and reads `ctx.BotInfo`.
- Per-bot command manifests generated from `[CommandDescription]` and `[CommandOrder]`. `WithCommandSync` with
  `CommandSyncMode.MissingOnly` advertises only each bot's commands plus shared commands at startup and never deletes
  manually managed commands.
- Nested bot settings bound from configuration and validated at startup.

## Commands

| Bot     | Command             | Behavior                                                      |
| ------- | ------------------- | ------------------------------------------------------------- |
| support | `/start`            | Replies with the support bot greeting.                        |
| support | `/ticket <message>` | Opens a sample support ticket with the remaining text.        |
| shop    | `/start`            | Replies with the shop bot greeting.                           |
| shop    | `/catalog`          | Lists the sample catalog.                                     |
| both    | `/help`             | Replies with the current bot name, username and command list. |

A bot-specific command sent to the other bot is not routed there. For example, `/ticket` is ignored by `shop`.

## Run locally

Both bots need real Telegram bot tokens. `appsettings.Development.json` contains local placeholders
(`100:local-token` for `support`, `200:local-token` for `shop`) so the project builds and tests run without secrets.
Set real values with environment variables or user-secrets:

```bash
dotnet user-secrets set "Telegram:SupportBot:Token" "123456:real-support-token" --project samples/Trivium.Sample.MultiBot
dotnet user-secrets set "Telegram:SupportBot:Username" "my_support_bot" --project samples/Trivium.Sample.MultiBot
dotnet user-secrets set "Telegram:ShopBot:Token" "789012:real-shop-token" --project samples/Trivium.Sample.MultiBot
dotnet user-secrets set "Telegram:ShopBot:Username" "my_shop_bot" --project samples/Trivium.Sample.MultiBot
dotnet run --project samples/Trivium.Sample.MultiBot
```

Environment variables work the same way:

```bash
Telegram__SupportBot__Token="123456:real-support-token" \
Telegram__SupportBot__Username="my_support_bot" \
Telegram__ShopBot__Token="789012:real-shop-token" \
Telegram__ShopBot__Username="my_shop_bot" \
dotnet run --project samples/Trivium.Sample.MultiBot
```

The placeholder tokens are rejected by Telegram. Command synchronization is best-effort and logs a warning without
stopping the host; polling opens its circuit breaker after three consecutive `401` responses and asks the host to shut
down. See [the resilience reference](../../docs/reference/resilience.md).

The host logs startup, both bot identities and graceful shutdown through the standard logging pipeline. Stop it with
Ctrl+C to drain each bot's in-flight update.

`tests/Trivium.Sample.Tests/Scenarios/MultiBot/MultiBotSampleTests.cs` drives both bots through their generated routes and
command manifests with `FakeTelegramBotClient` without network access.
