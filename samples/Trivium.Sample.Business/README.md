# Trivium business sample

An ASP.NET Core webhook host demonstrating Bot API 8–10 routing, typed payloads and `TriviumContext` helpers for
business accounts, Stars, gifts, Stories, checklists, guest mode, chat join request queries and reactions.

## What it demonstrates

- `[BusinessConnection]`, `[BusinessMessage]`, `[EditedBusinessMessage]` and `[DeletedBusinessMessages]` routing.
- Business actions through `ITelegramBotClient`: read/delete messages, profile name, Stories, checklists, Stars balance
  and business gifts.
- `ctx.RefundStarPaymentAsync`, `ctx.AnswerPreCheckoutAsync`, `ctx.AnswerGuestAsync`,
  `ctx.AnswerChatJoinRequestAsync` and `ctx.ReplyAsync`.
- Webhook secret validation, `AckMode.AfterProcess`, health checks and the generated allowed-update set.

The sample uses the inline commands `/start`, `/refund` and `/gift` for regular messages, and business-message
commands `/catalog`, `/read`, `/delete`, `/profile`, `/story`, `/checklist`, `/balance` and `/gifts`. A guest message
`/guest`, a chat join request, a pre-checkout query, a purchased paid media update, a message reaction, a business
connection update and the edited/deleted business updates complete the routing matrix.

## Run locally

```bash
dotnet run --project samples/Trivium.Sample.Business
```

The sample binds `Options/SampleOptions` from the `Telegram` configuration section.
`appsettings.Development.json` provides local Development placeholders (`100:local-token`, secret
`local-webhook-secret`, username `business_sample_bot`); override them for a real bot:

```bash
Telegram__Token="123456:real-token" \
Telegram__WebhookSecret="a-real-secret" \
Telegram__Username="my_bot" \
dotnet run --project samples/Trivium.Sample.Business
```

Business API calls use placeholder identifiers such as `business` and `sample-gift`; replace them with real
identifiers from a connected business account when running against Telegram. Tests drive the sample end-to-end through
`WebApplicationFactory` and `FakeTelegramBotClient`.

## Send a test update

```bash
curl -X POST http://localhost:5000/trivium/bots/100/updates \
  -H "Content-Type: application/json" \
  -H "X-Telegram-Bot-Api-Secret-Token: local-webhook-secret" \
  --data '{
    "update_id": 1,
    "business_message": {
      "message_id": 1,
      "date": 1767225600,
      "business_connection_id": "business",
      "chat": { "id": 42, "type": "private", "first_name": "Tester" },
      "from": { "id": 42, "is_bot": false, "first_name": "Tester" },
      "text": "/catalog"
    }
  }'
```

Health checks are available at `/health`; the endpoint is described in
[docs/reference/telegram-coverage.md](../../docs/reference/telegram-coverage.md).
