# Trivium Telegram bot

A Telegram bot built with [Trivium](https://github.com/VodemSharp/Trivium) and
[Telegram.Bot](https://github.com/TelegramBots/Telegram.Bot).

## Run locally

`appsettings.Development.json` contains local placeholders so the project builds without secrets. Set a real token
and username with environment variables:

```bash
Telegram__Token="123456:real-token" \
Telegram__Username="my_bot" \
dotnet run
```

When generated with `--transport webhook`, also set `Telegram__WebhookSecret` and point Telegram at
`/trivium/bots/{botId}/updates` (or use a tunnel in development):

```bash
Telegram__WebhookSecret="a-real-secret"
```

The health endpoint is available at `/health`. The host logs startup and graceful shutdown; stop it with Ctrl+C.

## Commands

| Command  | Behavior                                    |
| -------- | ------------------------------------------- |
| `/start` | Replies with the bot greeting.              |
| `/ping`  | Replies with `pong`.                        |
| `/noop`  | Accepts an update without calling Telegram. |

When generated with `--persistence postgres`, the project also includes `Persistence/` with a conversation state
store, SQL migrations under `Persistence/Migrations/`, `/state [value]` and `/clear` commands, and a `--migrate`
mode. Set `ConnectionStrings:trivium` before starting, then run the migration once:

```bash
ConnectionStrings__trivium="Host=localhost;Port=5432;Database=trivium;Username=postgres;Password=postgres" \
  dotnet run -- --migrate
dotnet run
```

The schema, SQL migrations and store are application code owned by this project.
