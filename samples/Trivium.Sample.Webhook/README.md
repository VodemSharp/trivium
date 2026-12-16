# Trivium webhook sample

A minimal ASP.NET Core host that receives Telegram updates through
`/trivium/bots/{botId}/updates`, dispatches them with the generated route table, replies through
`ITelegramBotClient`, and exposes the Trivium health checks at `/health`.

The sample uses `AckMode.AfterProcess`, a concurrency limit of 4 and a 10-second handler timeout.

## Run locally

```bash
dotnet run --project samples/Trivium.Sample.Webhook
```

The sample reads Telegram settings from `Options/SampleOptions`, bound from the `Telegram`
configuration section. `appsettings.Development.json` provides local Development placeholders
(`100:local-token`, secret `local-webhook-secret`, username `sample_bot`); override them with
environment variables or user-secrets for a real bot:

```bash
Telegram__Token="123456:real-token" \
Telegram__WebhookSecret="a-real-secret" \
Telegram__Username="my_bot" \
dotnet run --project samples/Trivium.Sample.Webhook
```

To let the sample register the webhook itself, set `Telegram__WebhookUrl` to the public HTTPS URL
(or a loopback URL in Development):

```bash
Telegram__WebhookUrl="https://example.test/trivium/bots/123456/updates" \
dotnet run --project samples/Trivium.Sample.Webhook
```

Without `Telegram__WebhookUrl`, the sample only receives updates; use a tunnel or Telegram's
`setWebhook` yourself.

## Send a test update

```bash
curl -X POST http://localhost:5000/trivium/bots/100/updates \
  -H "Content-Type: application/json" \
  -H "X-Telegram-Bot-Api-Secret-Token: local-webhook-secret" \
  --data '{
    "update_id": 1,
    "message": {
      "message_id": 1,
      "date": 1710000000,
      "chat": { "id": 1, "type": "private" },
      "from": { "id": 1, "is_bot": false, "first_name": "Tester" },
      "text": "/noop"
    }
  }'
```

`/noop` accepts an update without calling Telegram, so this works with the local placeholder token.
`/start` and `/ping` reply through the bot client; set a real `Telegram__Token` to see their replies.
A wrong or missing secret is rejected before dispatch.

## Secret rotation and IP allowlist

`WebhookOptions.PreviousSecret` and `PreviousSecretExpiresAt` keep the old secret valid during a rotation:

```csharp
bot.UseWebhook(options =>
{
    options.Secret = "new-secret";
    options.PreviousSecret = "old-secret";
    options.PreviousSecretExpiresAt =
        new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);
});
```

The previous secret is accepted only until the explicit deadline; leave both properties unset to disable
rotation. Set the new secret in Telegram (`setWebhook` or `UseWebhookManagement`), deploy the host with
both secrets, wait for Telegram to deliver with the new secret, then remove `PreviousSecret` and
`PreviousSecretExpiresAt`. Each request that authenticates with the previous secret is logged at
information level without the secret.

`AllowedNetworks` is an optional defense-in-depth allowlist. It never replaces the secret:

```csharp
options.AllowedNetworks.Add(IPNetwork.Parse("149.154.160.0/20"));
```

A request from an address outside every configured network is rejected with 403 after the secret check;
an empty list accepts every address. The remote address is the direct connection endpoint. Behind a proxy,
configure `ForwardedHeadersMiddleware` with trusted proxies or networks so `RemoteIpAddress` is the client
address.

## Host integration

`MapTriviumWebhook` returns an endpoint convention builder, so the host can compose it with ASP.NET Core
features. This example maps the endpoint at `/telegram/bots/{botId}/updates` and applies an
authorization policy and a rate limiter that the host configures:

```csharp
var webhooks = app.MapGroup("/telegram")
    .RequireAuthorization("telegram-webhook")
    .RequireRateLimiting("telegram");

webhooks.MapTriviumWebhook("/bots/{botId}/updates");
```

The endpoint carries `Trivium` OpenAPI metadata: it accepts `application/json` and declares its
200/400/401/403/404/409/413/415/500/503 responses. Add the `Microsoft.AspNetCore.OpenApi` package and
call `builder.Services.AddOpenApi()` and `app.MapOpenApi()` to publish it.

## Health

```bash
curl http://localhost:5000/health
```

`/health` is mapped by `MapTriviumHealth()` and returns JSON from the registry, transport and
managed-webhook checks registered by `AddTriviumHealthChecks()`:

```json
{
  "status": "Healthy",
  "totalDuration": "00:00:00.0010000",
  "checks": {
    "trivium-bot-registry": {
      "status": "Healthy",
      "description": "1 bot(s) configured.",
      "duration": "00:00:00.0001000",
      "data": {
        "main": { "transport": "Webhook" }
      }
    },
    "trivium-bot-transports": {
      "status": "Healthy",
      "description": "No polling bots are configured.",
      "duration": "00:00:00.0000800",
      "data": {
        "main": { "transport": "Webhook", "monitored": false }
      }
    },
    "trivium-bot-webhooks": {
      "status": "Healthy",
      "description": "No managed webhook bots are configured.",
      "duration": "00:00:00.0000500",
      "data": {}
    }
  }
}
```

When `Telegram__WebhookUrl` is set, the `trivium-bot-webhooks` entry includes the per-bot
`registered`, `pendingUpdates`, `maxConnections`, `lastErrorAt` and `lastError` fields. Exceptions are
never included.
