---
title: Telegram coverage
last_reviewed: 2026-12-23
code_globs:
  - src/Trivium/**
  - Directory.Packages.props
---

# Telegram coverage

[← Back to AGENTS.md](../../AGENTS.md)

**Related:** [Docs index](../README.md) · [Roadmap](../plan/roadmap.md) ·
[Architecture](../fundamental/architecture.md) · [Diagnostics](diagnostics.md)

## Baseline

| Item             | Version                         |
| ---------------- | ------------------------------- |
| `Telegram.Bot`   | `22.10.5.2`                     |
| Telegram Bot API | 10.5 (2026-11-22)               |
| Trivium target   | .NET 10                         |
| Update types     | 30 values (including `Unknown`) |

Trivium is a routing/hosting layer, not a second Bot API client. **Every Bot API method remains available** through
`ITelegramBotClient`. This document tracks what Trivium adds on top: routing, typed contexts, helpers and samples.

## Support levels

| Level           | Meaning                                                                               |
| --------------- | ------------------------------------------------------------------------------------- |
| **Routed**      | The update type has a route attribute and reaches a handler.                          |
| **Typed**       | The handler receives the update payload with a precise .NET type.                     |
| **Helper**      | Trivium ships a convenience method for the common operation.                          |
| **Passthrough** | Use `ITelegramBotClient` directly; Trivium documents the pattern but adds no wrapper. |
| **Sample**      | A runnable sample demonstrates the flow end-to-end.                                   |
| **N/A**         | Not applicable to a server-side framework (e.g. client-side Mini App storage).        |

A feature can be Routed + Typed + Passthrough without a helper. That is intentional: the helper surface stays small.

## Update types

`UpdateKind` mirrors `Telegram.Bot.Types.Enums.UpdateType`. Attribute names are the convenience layer; every route can
also be declared with `[UpdateHandler(UpdateKind.X)]`.

|   # | `UpdateType`               | Telegram.Bot property / type                            | Convenience attribute        | Level                 | Notes                                  |
| --: | -------------------------- | ------------------------------------------------------- | ---------------------------- | --------------------- | -------------------------------------- |
|   1 | `Message`                  | `Message` / `Message`                                   | `[MessageCommand]`           | Routed, Typed, Helper | Templates with captures, default       |
|   2 | `EditedMessage`            | `EditedMessage` / `Message`                             | `[EditedMessageCommand]`     | Routed, Typed         | Same argument model                    |
|   3 | `ChannelPost`              | `ChannelPost` / `Message`                               | `[ChannelPostCommand]`       | Routed, Typed         | Actor is the channel, not a user       |
|   4 | `EditedChannelPost`        | `EditedChannelPost` / `Message`                         | `[EditedChannelPostCommand]` | Routed, Typed         |                                        |
|   5 | `CallbackQuery`            | `CallbackQuery` / `CallbackQuery`                       | `[CallbackQuery]`            | Routed, Typed, Helper | Colon-separated templates              |
|   6 | `InlineQuery`              | `InlineQuery` / `InlineQuery`                           | `[InlineQuery]`              | Routed, Typed, Helper | `AnswerInlineQuery` helper             |
|   7 | `ChosenInlineResult`       | `ChosenInlineResult` / `ChosenInlineResult`             | `[ChosenInlineResult]`       | Routed, Typed         |                                        |
|   8 | `ShippingQuery`            | `ShippingQuery` / `ShippingQuery`                       | `[ShippingQuery]`            | Routed, Typed, Helper | Answer success/failure                 |
|   9 | `PreCheckoutQuery`         | `PreCheckoutQuery` / `PreCheckoutQuery`                 | `[PreCheckoutQuery]`         | Routed, Typed, Helper | Answer with/without error              |
|  10 | `Poll`                     | `Poll` / `Poll`                                         | `[Poll]`                     | Routed, Typed         | Poll state updates                     |
|  11 | `PollAnswer`               | `PollAnswer` / `PollAnswer`                             | `[PollAnswer]`               | Routed, Typed         | Includes option persistent ids         |
|  12 | `ChatMember`               | `ChatMember` / `ChatMemberUpdated`                      | `[ChatMember]`               | Routed, Typed         | `ChatMemberUpdated`, not `ChatMember`  |
|  13 | `MyChatMember`             | `MyChatMember` / `ChatMemberUpdated`                    | `[MyChatMember]`             | Routed, Typed         | Bot's own membership                   |
|  14 | `ChatJoinRequest`          | `ChatJoinRequest` / `ChatJoinRequest`                   | `[ChatJoinRequest]`          | Routed, Typed, Helper | Approve/decline; query answer          |
|  15 | `BusinessConnection`       | `BusinessConnection` / `BusinessConnection`             | `[BusinessConnection]`       | Routed, Typed         | Connection enabled/disabled            |
|  16 | `BusinessMessage`          | `BusinessMessage` / `Message`                           | `[BusinessMessage]`          | Routed, Typed, Sample | Business account inbox                 |
|  17 | `EditedBusinessMessage`    | `EditedBusinessMessage` / `Message`                     | `[EditedBusinessMessage]`    | Routed, Typed, Sample |                                        |
|  18 | `DeletedBusinessMessages`  | `DeletedBusinessMessages` / `BusinessMessagesDeleted`   | `[DeletedBusinessMessages]`  | Routed, Typed, Sample |                                        |
|  19 | `MessageReaction`          | `MessageReaction` / `MessageReactionUpdated`            | `[MessageReaction]`          | Routed, Typed         | Added/removed reactions                |
|  20 | `MessageReactionCount`     | `MessageReactionCount` / `MessageReactionCountUpdated`  | `[MessageReactionCount]`     | Routed, Typed         | Aggregate counts                       |
|  21 | `ChatBoost`                | `ChatBoost` / `ChatBoostUpdated`                        | `[ChatBoost]`                | Routed, Typed         |                                        |
|  22 | `RemovedChatBoost`         | `RemovedChatBoost` / `ChatBoostRemoved`                 | `[RemovedChatBoost]`         | Routed, Typed         |                                        |
|  23 | `PurchasedPaidMedia`       | `PurchasedPaidMedia` / `PaidMediaPurchased`             | `[PurchasedPaidMedia]`       | Routed, Typed         | Stars payment for paid media           |
|  24 | `GuestMessage`             | `GuestMessage` / `Message`                              | `[GuestMessage]`             | Routed, Typed, Sample | Guest mode                             |
|  25 | `ManagedBot`               | `ManagedBot` / `ManagedBotUpdated`                      | `[ManagedBot]`               | Routed, Typed         | Managed bot created/token changed      |
|  26 | `Subscription`             | `Subscription` / `BotSubscriptionUpdated`               | `[Subscription]`             | Routed, Typed         | User payment subscription changed      |
|  27 | `StoppedMessageGeneration` | `StoppedMessageGeneration` / `MessageGenerationStopped` | `[StoppedMessageGeneration]` | Routed, Typed         | User stopped draft generation          |
|  28 | `WidgetQuery`              | `WidgetQuery` / `WidgetQuery`                           | `[WidgetQuery]`              | Routed, Typed, Helper | Colon-separated templates; answer/edit |
|  29 | `SharedWidgetQuery`        | `SharedWidgetQuery` / `SharedWidgetQuery`               | `[SharedWidgetQuery]`        | Routed, Typed, Helper | Colon templates; forwarded widget      |
|  30 | `Unknown`                  | no payload                                              | `[UpdateHandler]` catch-all  | Routed                | Logged; never throws                   |

### Update-kind rules

- `UpdateKind` is derived from `Update.Type`, not by probing nullable properties. Telegram.Bot computes `Update.Type`
  from the payload, so a payload that is `null` while `Type` says otherwise cannot occur; an update without a payload
  resolves to `Unknown`, is logged at warning level with the update log scope, and is routed to the catch-all when one
  is configured. Without a catch-all it is acknowledged and dropped; it never throws or stops the transport loop.
- `ChannelPost`/`EditedChannelPost` have a chat but no user actor; role/state guards that require a user must deny or
  skip explicitly.
- `MyChatMember` and `ChatMember` both carry `ChatMemberUpdated`; they are distinct update kinds but the same payload
  type.
- `BusinessMessage`/`EditedBusinessMessage`/`GuestMessage` are `Message` payloads delivered through different update
  slots. The handler receives the payload as a parameter, and the update kind tells it which workflow it belongs to.
- `UpdateKind.TryGetPayloadType(out Type)` returns exactly that mapping: `true` and the payload type for a recognized
  kind, `false` for `Unknown`. The generator compares its own map with this projection, so handler parameter typing
  cannot drift from the kernel.

Actor and chat resolution is implemented for every kind above. `UpdateEnvelope.Create` resolves the acting identity
into a closed `Actor` hierarchy — `UserActor` for a user, `ChatActor` for channel, anonymous-admin and guest-caller
cases — and exposes the conversation chat. Where the Bot API declares the actor as a complementary pair
(`PollAnswer.User`/`VoterChat`, `MessageReactionUpdated.User`/`ActorChat`), exactly one member must be present;
anything else, like a message with no sender at all, is a `MalformedUpdateException` rather than a `null` actor.
Every kind has a convenience routing attribute, a typed handler payload and an `UpdateBuilder` fixture. The
[helper surface](#Helper%20surface) below lists the context helpers and the Telegram.Bot members used directly.

## Feature matrix

This matrix tracks **Trivium-provided support**, not the existence of the Bot API method. Every method is available
via `ITelegramBotClient` (Passthrough) even when Trivium adds no helper.

| Feature                         | Representative API / types                                                                                                                      | Support in 1.0                                  |
| ------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------- |
| Business connections            | `BusinessConnection`, `GetBusinessConnection`                                                                                                   | Routed, Typed, Passthrough                      |
| Business messages               | `BusinessMessage`, `ReadBusinessMessage`, `DeleteBusinessMessages`                                                                              | Routed, Typed, Sample                           |
| Business profile                | `SetBusinessAccountName/Username/Bio/ProfilePhoto`, `RemoveBusinessAccountProfilePhoto`                                                         | Passthrough, Sample                             |
| Business gifts/stars            | `GetBusinessAccountGifts`, `GetBusinessAccountStarBalance`, `TransferBusinessAccountStars`, `ConvertGiftToStars`, `UpgradeGift`, `TransferGift` | Passthrough, Sample                             |
| Business stories                | `PostStory`, `RepostStory`, `EditStory`, `DeleteStory`                                                                                          | Passthrough, Sample                             |
| Business checklists             | `SendChecklist`, `EditMessageChecklist`                                                                                                         | Passthrough, Sample                             |
| Telegram Stars                  | `GetMyStarBalance`, `GetStarTransactions`, `RefundStarPayment`, `EditUserStarSubscription`                                                      | Passthrough, Helper (refund)                    |
| Gifts                           | `GetAvailableGifts`, `SendGift`, `GiftPremiumSubscription`, `GetUserGifts`, `GetChatGifts`                                                      | Passthrough, Sample                             |
| Unique gifts                    | `UniqueGift`, `UpgradeGift`, `ConvertGiftToStars`, `TransferGift`                                                                               | Passthrough, Sample                             |
| Gift presentation               | `GiftBackground`, `UniqueGiftColors`, gift variant fields                                                                                       | Passthrough                                     |
| Stories                         | `Story`, story service messages                                                                                                                 | Routed where applicable, Passthrough            |
| Checklists                      | `Checklist`, `ChecklistTasksDone`, `ChecklistTasksAdded`, reply to task                                                                         | Typed where applicable, Passthrough             |
| Rich messages                   | `SendRichMessage`, `SendRichMessageDraft`, `InputRichMessage`, rich blocks                                                                      | Helper (`SendHtml`/`EditHtml`), Passthrough     |
| Rich message buttons            | `RichMessageButton`, `RichTextButton`                                                                                                           | Passthrough                                     |
| HTML widgets                    | `SendWidget`, `WidgetQuery`, `AnswerWidgetQuery`, `EditMessageWidgetData`                                                                       | Routed, Typed, Helper, Sample                   |
| Shared widgets                  | `SendSharedWidget`, `SharedWidgetQuery`, `EditSharedWidgetData`                                                                                 | Routed, Typed, Helper                           |
| Bot settings                    | `SetMySettings`, `BotFullInfo`                                                                                                                  | Passthrough                                     |
| Ephemeral messages              | `EphemeralMessageParameters`, send/edit/delete, `receiver_user`, `ephemeral_message_id`                                                         | Typed, Passthrough, Helper (reply)              |
| Guest mode                      | `GuestMessage`, `AnswerGuestQuery`, guest caller fields                                                                                         | Routed, Typed, Helper (answer), Sample          |
| Managed bots                    | `ManagedBot` update, `GetManagedBotToken`, `ReplaceManagedBotToken`, access settings                                                            | Routed, Typed, Passthrough                      |
| Communities                     | `Community`, `CommunityChatAdded/Removed/Joined` service messages                                                                               | Typed service messages, Passthrough             |
| Suggested posts                 | `ApproveSuggestedPost`, `DeclineSuggestedPost`, `SuggestedPost*` service messages                                                               | Typed service messages, Passthrough, Helper     |
| Direct messages in channels     | `DirectMessagesTopic`, `direct_messages_topic_id`, `DirectMessagePriceChanged`                                                                  | Typed, Passthrough                              |
| Live photos                     | `SendLivePhoto`, `InputMediaLivePhoto`, `PaidMediaLivePhoto`                                                                                    | Passthrough, Helper (send)                      |
| Poll media                      | `PollMedia`, `InputPollMedia`, `InputPollOptionMedia`                                                                                           | Typed, Passthrough                              |
| Polls                           | multiple correct answers, options added/deleted, descriptions, country codes, members-only, revoting/shuffle, persistent ids                    | Typed, Passthrough                              |
| Reactions                       | `SetMessageReaction`, `DeleteMessageReaction`, `DeleteAllMessageReactions`, `MessageReaction*` updates                                          | Routed, Typed, Helper                           |
| Boosts                          | `ChatBoost`, `RemovedChatBoost`, `GetUserChatBoosts`                                                                                            | Routed, Typed, Passthrough                      |
| Paid media                      | `PurchasedPaidMedia`, `SendPaidMedia`, paid media types                                                                                         | Routed, Typed, Passthrough                      |
| Verification                    | `VerifyUser`, `VerifyChat`, `RemoveUserVerification`, `RemoveChatVerification`                                                                  | Passthrough, Helper                             |
| Profile photos                  | `SetMyProfilePhoto`, `RemoveMyProfilePhoto`                                                                                                     | Passthrough                                     |
| Profile audios                  | `GetUserProfileAudios`                                                                                                                          | Passthrough                                     |
| First profile audio             | `ChatFullInfo.FirstProfileAudio`                                                                                                                | Passthrough                                     |
| Video qualities                 | `Video.Qualities`, `VideoQuality`                                                                                                               | Passthrough                                     |
| Private-chat topics             | `has_topics_enabled`, `message_thread_id`, `is_topic_message` in private chats                                                                  | Typed, Passthrough                              |
| Topic permissions               | `allows_users_to_create_topics`                                                                                                                 | Passthrough                                     |
| User rating                     | `ChatFullInfo.Rating`, `UserRating`                                                                                                             | Passthrough                                     |
| Personal chat messages          | `GetUserPersonalChatMessages`                                                                                                                   | Passthrough                                     |
| Emoji status                    | `SetUserEmojiStatus`                                                                                                                            | Passthrough                                     |
| Member tags                     | `SetChatMemberTag`, `sender_tag`, `ChatMemberMember.Tag`                                                                                        | Passthrough, Typed                              |
| Owner changes                   | `ChatOwnerLeft`, `ChatOwnerChanged` service messages                                                                                            | Typed, Passthrough                              |
| Paid message price changes      | `PaidMessagePriceChanged`                                                                                                                       | Typed, Passthrough                              |
| Direct message price changes    | `DirectMessagePriceChanged`                                                                                                                     | Typed, Passthrough                              |
| Message drafts                  | `SendMessageDraft`, `SendRichMessageDraft`, `StoppedMessageGeneration`                                                                          | Routed, Typed, Passthrough                      |
| Chat join request queries       | `AnswerChatJoinRequestQuery`, `SendChatJoinRequestWebApp`                                                                                       | Routed (`ChatJoinRequest`), Helper, Passthrough |
| Mini Apps                       | `AnswerWebAppQuery`, `SavePreparedInlineMessage`, `SavePreparedKeyboardButton`, `initData` validation                                           | Helper (validation), Passthrough                |
| Webhook management              | `SetWebhook`, `DeleteWebhook`, `GetWebhookInfo`, secret, allowed updates, max connections                                                       | Helper (hosting), Typed options                 |
| Command manifest                | `SetMyCommands`, scopes, languages, ephemeral commands                                                                                          | Helper (sync; localized per language/scope)     |
| Custom emoji in buttons         | `icon_custom_emoji_id`                                                                                                                          | Passthrough                                     |
| Disabled buttons                | `disabled` / `DisabledButton`                                                                                                                   | Passthrough                                     |
| Force reply in inline keyboards | `force_reply`                                                                                                                                   | Passthrough                                     |
| Date/time entities              | `MessageEntity` type `date_time`                                                                                                                | Passthrough                                     |
| Poll option add/delete          | `PollOptionAdded`, `PollOptionDeleted` service messages                                                                                         | Typed, Passthrough                              |
| Paid broadcasts                 | BotFather setting; rate limit up to 1000 msg/s, 0.1 Stars/message over 30/s                                                                     | Documentation only                              |
| Bot-to-bot communication        | BotFather setting; no API method                                                                                                                | Documentation only                              |
| Mini App device/secure storage  | Client-side JavaScript APIs                                                                                                                     | N/A                                             |

## Helper surface

Helpers exist to remove repetitive boilerplate, not to fork the Bot API. The 1.0 set:

| Helper                                                                     | Purpose                                                                                                 |
| -------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------- |
| `ctx.ReplyAsync`                                                           | Reply to the current message with `ReplyParameters` correctly set; an overload sends ephemeral messages |
| `ctx.SendAsync`                                                            | Send to the current chat without repeating `ChatId`                                                     |
| `ctx.EditAsync`                                                            | Edit the current message or callback inline message text                                                |
| `ctx.DeleteAsync`                                                          | Delete the current message                                                                              |
| `ctx.AnswerCallbackAsync`                                                  | Answer a callback query, with optional text and alert flag                                              |
| `ctx.AnswerInlineAsync`                                                    | Answer an inline query with results                                                                     |
| `ctx.AnswerShippingAsync`                                                  | Answer a shipping query with options or an error                                                        |
| `ctx.AnswerPreCheckoutAsync`                                               | Answer a pre-checkout query successfully or with an error                                               |
| `ctx.AnswerGuestAsync`                                                     | Answer the guest message query                                                                          |
| `ctx.AnswerWidgetAsync` / `ctx.EditWidgetDataAsync`                        | Answer a widget query and edit the widget message's public/chat state                                   |
| `ctx.AnswerChatJoinRequestAsync` / `SendChatJoinRequestWebAppAsync`        | Answer a chat join request query with a result or a Mini App                                            |
| `ctx.SetReactionAsync` / `DeleteReactionAsync` / `DeleteAllReactionsAsync` | Set or remove reactions on the current message or in the current chat                                   |
| `ctx.RefundStarPaymentAsync`                                               | Refund a Stars payment made by the update's user actor                                                  |
| `ctx.VerifyAsync` / `RemoveVerificationAsync`                              | Verify or unverify the update's user or chat actor, with optional description formatting                |
| `ctx.ApproveSuggestedPostAsync` / `DeclineSuggestedPostAsync`              | Approve or decline the suggested post the update carries                                                |
| `ctx.SendLivePhotoAsync`                                                   | Send a live photo to the current chat                                                                   |
| `ctx.DownloadFileAsync`                                                    | Download a file with pre-download and streaming size limits and cancellation                            |
| `ctx.SendHtmlAsync` / `EditHtmlAsync`                                      | Thin wrappers over Telegram.Bot's `SendHtml`/`EditHtml`/`EditHtmlInline`; Telegram.Bot parses the HTML  |
| `WebAppInitDataValidator.Validate`                                         | Validate Mini App `initData` with constant-time HMAC and expiry                                         |
| `Message.MessageLink()`                                                    | Telegram.Bot member used directly on the typed payload; Trivium adds no wrapper                         |
| `Message.IsServiceMessage`                                                 | Telegram.Bot member used directly on the typed payload; Trivium adds no wrapper                         |
| `ChatMember.IsInChat` / `IsAdmin`                                          | Telegram.Bot members used directly on `ChatMemberUpdated`; Trivium adds no wrapper                      |

Rules:

- Helpers never swallow Telegram API failures; `ApiRequestException` propagates unchanged with its error code,
  description and parameters.
- Helpers never add a second name for an existing Telegram.Bot method. Existing members such as `Message.MessageLink()`,
  `Message.IsServiceMessage`, `ChatMember.IsInChat` and `ChatMember.IsAdmin` are used directly on the typed payload.
- Helpers are `TriviumContext` members or the stateless `WebAppInitDataValidator`; they do not allocate a second client.
- Advanced options always remain reachable via the `ITelegramBotClient` overloads.
- Helpers resolve the update's chat, message or query identifiers and throw `InvalidOperationException` before calling
  Telegram when the update cannot support the operation.
- Reaction helpers resolve the current message for message-bearing updates and the reacted message for
  `message_reaction` and `message_reaction_count` updates.
- Telegram.Bot's HTML helpers do not yet accept a cancellation token; `SendHtmlAsync` and `EditHtmlAsync` check `ct`
  before calling them, then delegate parsing and delivery to Telegram.Bot.
- `DownloadFileAsync` enforces `maxBytes` against the payload's declared size, the size reported by `GetFile`, and the
  bytes actually written to the destination stream. The destination stream remains owned by the caller.
- `WebAppInitDataValidator.Validate` rejects malformed payloads, invalid signatures, duplicate fields, expired payloads
  and payloads issued in the future; the signature comparison uses `CryptographicOperations.FixedTimeEquals`. The
  returned `WebAppInitData` exposes typed `User`, `UserId`, `Receiver`, `Chat`, `ChatType`, `ChatInstance`, `QueryId`,
  `StartParam`, `CanSendAfter`, `Signature` and `AuthDate` values while `Fields` keeps every decoded field for forward
  compatibility.

## Commands and localization

- The generator emits `CommandManifestEntry` items from granular command metadata: `Command`, `Description`, `Scope`,
  `Language`, `Hidden` and `Ephemeral`. The full manifest is exposed through
  `ITriviumApplication.GetCommandManifest`; `GetCommands` remains the advertised default-language `BotCommand` list.
- Route attributes stay routing-only. Command metadata uses method-level attributes:
  - `[CommandDescription("...")]` — default description; repeat with `Language = "de"` for localized descriptions;
  - `[CommandOrder(n)]`, `[CommandHidden]`, `[CommandEphemeral]`;
  - `[CommandScope(BotCommandScopeType.X)]` — narrows the command to one Telegram scope type.
- Without `[CommandScope]`, an entry joins every scope configured with `WithCommandSync`. Specific chat, chat
  administrator and chat member identifiers come from those configured scopes at runtime.
- An optional `ICommandDescriptionLocalizer` registered in DI resolves descriptions per `(command, language)` before
  sync. Returning `null` or whitespace falls back to the declared description for that language, then the default
  description. `WithCommandLanguages("de", "fr")` adds languages without explicit description attributes. No resx or
  `ResourceManager` is required by Trivium.
- `SetMyCommands` sync is opt-in and supports:
  - default, all private chats, all group chats, all chat administrators;
  - specific chat, chat administrators, chat member;
  - per-language descriptions with fallback.
- Ephemeral commands: Telegram supports `is_ephemeral`; Trivium exposes `[CommandEphemeral]` and sets
  `BotCommand.IsEphemeral`.
- Command text normalization is consistent with routing: template whitespace is collapsed, and `/command@bot` mentions
  are stripped before routing while the manifest advertises the bare command name. Invalid command metadata produces
  `TRIVIUM0017`.
- Command descriptions should be short, imperative and localized. A non-hidden command without a default description
  produces a `TRIVIUM0009` warning.
- Sync never deletes manually managed commands unless `CommandSyncMode.Replace` is explicit.

## Coverage tests

The matrix is only credible if it is tested:

- **One test per update kind:** build a realistic `Update`, dispatch it, assert the handler ran with the right typed
  payload and actor.
- **Golden JSON fixtures:** serialized Telegram-shaped JSON fixtures under `tests/Trivium.Tests/Fixtures/Coverage`
  deserialize with Telegram.Bot's source-gen context, dispatch through the test host and capture the response request.
  Fixtures are versioned with the Bot API baseline.
- **Drift check:** a test enumerates `Enum.GetValues<UpdateType>()` and asserts every value has a route attribute and a
  fixture. Adding a new Telegram.Bot update kind fails the build until covered.
- **Feature matrix check:** a test reads this document's update-type table and feature matrix and compares
  them with the hand-maintained coverage tables; adding, removing or reclassifying a row fails until both agree. The
  matrix is part of the definition of done.
- **Unknown update:** a synthetic unknown update is logged and routed to the catch-all without throwing.
- **Malformed payload:** `Type` says `Message` but `Message` is null → handled, not `NullReferenceException`.

## Business sample

`samples/Trivium.Sample.Business` is a runnable webhook sample for routing and helpers. It handles business
connections, business messages, edited and deleted business messages, business profile, Stories, checklists, Stars
balance and refunds, gifts, pre-checkout queries, purchased paid media, guest messages, chat join request queries and
message reactions. Start it with `dotnet run --project samples/Trivium.Sample.Business`; the Development configuration
provides local placeholders. `Trivium.Sample.Tests` drives it end-to-end through `WebApplicationFactory` and
`FakeTelegramBotClient`, including the allowed-update set.

## Checkout sample

`samples/Trivium.Sample.Checkout` is a runnable polling sample that mirrors the Trivium Pass preview on the
documentation site and exercises HTML widgets and Telegram Stars payments end-to-end:
`[MessageCommand("/start")]`, a welcome photo with three direct pass choices (`pass:item:{item}`), one `SendWidget`
message with a two-line caption and interactive templated `[WidgetQuery]` start-date calendar
(`date:select:{date}`, `date:confirm`, `date:sync`; today through 60 days ahead),
`EditMessageWidgetData` / `AnswerWidgetQuery` helpers, send-new-then-delete replacement of superseded bot messages
through `DeleteMessage` (the welcome photo and widget are deleted after their replacements arrive), a Stars
`SendInvoice` sent on calendar confirmation (`providerToken: ""`, `currency: "XTR"`), `[PreCheckoutQuery]` validation
and successful-payment fulfilment sending the purchased pass photo with the pass code while keeping the paid invoice as
the receipt. A successful payment that fails validation, including when no active order exists, is refunded through
`RefundStarPayment` and the matching order is marked `Refunded`; already paid or refunded orders are not refunded again.
`/paysupport` satisfies the Telegram Stars payment-support command requirement. The Development configuration provides
local placeholders and the sample README covers a real bot token and Telegram's test environment via
`UseTestEnvironment`. The sample's app-owned conversation state mirrors the PostgreSQL sample: strongly typed
`ConversationStateKey` and `ConversationStateName`, versioned `ConversationState<T>` payloads,
`ConversationStateRepository` with `FindAsync` / `UpsertAsync` / `ExistsAsync` / `DeleteAsync`, all in memory.
`Trivium.Sample.Tests` drives the generated routes with `FakeTelegramBotClient` and checks the widget HTML size limits,
state versions, Stars invoice validation and missing-order refunds.

## Maintenance cadence

Telegram ships Bot API updates every few months; Telegram.Bot follows. When a new version lands:

1. Bump `Telegram.Bot` in `Directory.Packages.props`.
2. Run the drift test; it lists new `UpdateType` values and missing fixtures.
3. Add update kinds, attributes, typed accessors and fixtures.
4. Update this matrix and the release notes.
5. Add helpers only when the pattern is clearly repetitive; otherwise mark Passthrough.
6. Re-run AOT/trim analysis and the full integration suite.

No release ships with an unclassified update kind.
