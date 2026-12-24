# Trivium Pass checkout sample

A runnable Trivium Pass checkout bot that sells pass tiers for Telegram Stars and mirrors the Trivium Pass preview
on the Trivium documentation site. It demonstrates generated routing, a pass menu with inline callbacks, an
interactive HTML start-date calendar widget (`sendWidget` / `widget_query`), keyed conversation state and Telegram
Stars payments.

## What it demonstrates

- `[MessageCommand("/start")]` sends the welcome photo with an inline keyboard listing the three Stars-priced passes
  directly (`Day Pass · 5 Stars`, `Week Pass · 12 Stars`, `Month Pass · 25 Stars`).
- `[CallbackQuery]` handlers answer the callback, send one HTML widget message with `SendWidget` containing the
  start-date calendar and a two-line caption (`Week Pass selected.` / `When should the pass start?`), then delete the
  superseded welcome photo with `DeleteMessage`.
- Templated `[WidgetQuery("date:select:{date}")]`, `[WidgetQuery("date:confirm")]` and `[WidgetQuery("date:sync")]`
  routes receive `TelegramWidget.request(...)` taps and capture the selected date; a default `[WidgetQuery]` answers
  unknown requests. The handlers validate the message, pass state and selectable date range (today through 60 days ahead
  from `TimeProvider`), update the widget's `chat_data` through `EditMessageWidgetData` and answer with
  `AnswerWidgetQuery`. The calendar picks a start date; confirming it marks the order invoiced, sends the Stars invoice
  immediately, then deletes the superseded widget message.
- Conversation state is application-owned and mirrors the PostgreSQL sample: strongly typed
  `ConversationStateKey` / `ConversationStateName` identifiers and versioned `ConversationState<T>` payloads (keys,
  payload snapshots, `CreatedAt` / `UpdatedAt` from `TimeProvider`).
  `ConversationStateRepository` (`Persistence/Repositories/ConversationStateRepository.cs`) implements `ExistsAsync`,
  `FindAsync`, `UpsertAsync` and `DeleteAsync` in memory and tracks claimed refund charge ids; production bots replace
  it with their own database repository and idempotent payment fulfilment.
- The Stars `SendInvoice` uses `providerToken: ""`, `currency: "XTR"`, the chosen pass tier's Stars price and a
  description containing the start date.
- `[PreCheckoutQuery]` validates the pass payload, `XTR` currency and Star amount, then answers.
- `[MessageCommand]` (the default message route) handles the `SuccessfulPayment` message, updates the immutable pass
  payload with `with`, calls `UpsertAsync` and fulfils the order with a pass code and confirmation; other text messages
  are ignored. A successful payment that fails validation, including when no active order exists, is refunded through
  `RefundStarPayment`, marks the matching order `Refunded` with the charge id, and is not fulfilled; already paid or
  refunded orders are not refunded again. The paid invoice stays in the chat as the receipt while the final confirmation
  is appended below it.
- `/cancel` deletes the conversation state and replies; `/paysupport` provides the Telegram Stars payment-support
  command.

Handlers are split between two controllers: `PassController` owns `/start`, the pass choice, the start-date calendar
widget, `[WidgetQuery]` updates and stale-callback fallback; `CheckoutController` owns invoice creation,
`/cancel`, `/paysupport`, pre-checkout validation and successful-payment fulfilment. `MessageCleanupService`
(`Services/MessageCleanupService.cs`) deletes a bot message after its replacement is sent and logs deletion failures
without blocking the new step; the stored widget and invoice message ids live in `PassOrder`. Rejected payment
validation logs warnings with the pass number, order status, and received/expected currency or amount, and refunds
rejected successful payments; raw invoice payloads are never logged.

The pass tier value (`ValueObjects/PassTier.cs`), available tier lookup
(`Persistence/Repositories/PassTierRepository.cs`), start-date value (`ValueObjects/PassStartDate.cs`), embedded photos
(`ValueObjects/EmbeddedPhoto.cs`) and in-memory state repository are deliberately sample code. Replace the repositories
with your own persistence in production.

## Run locally

The sample uses Telegram Stars, so no payment provider token is required. Create a bot with
[@BotFather](https://t.me/BotFather) and set its token with user-secrets or an environment variable:

```bash
dotnet user-secrets set "Telegram:Token" "123456:real-token" --project samples/Trivium.Sample.Checkout
dotnet run --project samples/Trivium.Sample.Checkout
```

The bot username is not configured; Trivium resolves it with `GetMe` at startup. Environment variables work the same
way (`Telegram__Token`). `appsettings.Development.json` contains a local placeholder token so the project builds and
tests run without secrets. Widgets can be sent only to private chats in production; the bot uses polling, so no public
webhook URL is needed. Send `/start` to the bot to begin.

To test Stars without real Stars, create a separate test account and test bot in Telegram's test environment (see
Telegram's bot testing documentation), then point the sample at it:

```bash
dotnet user-secrets set "Telegram:Token" "<test-bot-token>" --project samples/Trivium.Sample.Checkout
dotnet user-secrets set "Telegram:UseTestEnvironment" "true" --project samples/Trivium.Sample.Checkout
dotnet run --project samples/Trivium.Sample.Checkout
```

The `UseTestEnvironment` option switches `Telegram.Bot` to Telegram's `/test/` endpoints. Test-environment Stars
availability can vary; verify the test account can hold test Stars before relying on the full purchase flow. Production
payments use real Telegram Stars.

## Flow

```text
/start
  → welcome photo + Day Pass · 5 Stars / Week Pass · 12 Stars / Month Pass · 25 Stars
Week Pass
  → widget message: "Week Pass selected." / "When should the pass start?"
    + start-date calendar (today through +60 days → Confirm 24 Dec) → welcome photo deleted
date confirm
  → Stars invoice: Trivium Pass #4821 · Week Pass · Starts 24 Dec · 12 XTR
    → widget deleted (invoice stays as receipt)
Pay
  → PreCheckoutQuery → SuccessfulPayment
    → purchased pass photo + "✅ Trivium Pass #4821 is ready!" + pass start + pass code
```

The pass order is user-global (`ChatId = null` in the state key) because Telegram pre-checkout queries carry no chat id;
a per-chat order store would resolve the chat from the invoice payload instead. The widget HTML lives in
`Widgets/PassStartDateWidget.html` (an embedded resource) and stays under the Bot API limits (32 KB UTF-8, 4 KB zlib).
It renders the calendar grid from `chatData` between the server-provided `min` and `max` dates, uses
`window.TelegramWidget` with `request`, `chatData`, `chatDataChanged` and theme CSS variables, and has no network
access.
`PassStartDateWidget.Render()` returns the calendar markup sent with width `288` and automatic height (the `height`
parameter is omitted), so the full calendar and confirm button are always visible. The welcome photo and the Day, Week
and Month purchased-pass photos are embedded resources matching the documentation site preview; payment fulfilment sends
the photo for the purchased tier with the pass-code caption.

`tests/Trivium.Sample.Tests/Scenarios/Checkout/CheckoutSampleTests.cs` drives the generated routes with
`FakeTelegramBotClient` without network access, including Stars invoice validation, missing-order refunds, widget
state and state version/timestamp behavior.
