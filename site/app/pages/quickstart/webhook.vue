<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "_1-create-the-project", text: "1. Create the project", depth: 2 },
    { id: "_2-configure-token-and-secret", text: "2. Configure token and secret", depth: 2 },
    { id: "_3-test-the-endpoint-locally", text: "3. Test the endpoint locally", depth: 2 },
    { id: "_4-point-telegram-at-your-host", text: "4. Point Telegram at your host", depth: 2 },
    { id: "_5-handle-timeouts-and-retries", text: "5. Handle timeouts and retries", depth: 2 },
    { id: "_6-next-steps", text: "6. Next steps", depth: 2 },
];

const code0 = String.raw`dotnet new trivium-bot -n MyBot --transport webhook
cd MyBot`;

const code2 = String.raw`export Telegram__Token="123456789:your-real-token"
export Telegram__Username="my_bot"
export Telegram__WebhookSecret="a-long-random-webhook-secret"
export BOT_ID="$(printf '%s' "$Telegram__Token" | cut -d: -f1)"`;

const code3 = String.raw`curl -X POST "http://localhost:5080/trivium/bots/$BOT_ID/updates" \
  -H "Content-Type: application/json" \
  -H "X-Telegram-Bot-Api-Secret-Token: $Telegram__WebhookSecret" \
  --data '{
    "update_id": 1,
    "message": {
      "message_id": 1,
      "date": 1767225600,
      "chat": { "id": 42, "type": "private", "first_name": "Tester" },
      "from": { "id": 42, "is_bot": false, "first_name": "Tester" },
      "text": "/noop"
    }
  }'`;

const code4 = String.raw`curl "https://api.telegram.org/bot$Telegram__Token/setWebhook" \
  -d "url=https://your-tunnel.example/trivium/bots/$BOT_ID/updates" \
  -d "secret_token=$Telegram__WebhookSecret"`;
</script>

<template>
    <DocPage
        slug="quickstart/webhook"
        title="Webhook quickstart"
        description="Create, configure and expose a webhook Trivium bot."
        :headings="headings"
    >
        <p>Webhooks let Telegram push updates to your ASP.NET Core host. The endpoint validates a secret header and request limits before dispatch, and returns a status code that tells Telegram whether to retry.</p>
        <h2 id="_1-create-the-project">1. Create the project</h2>
        <CodeBlock lang="bash" :code="code0" />
        <p>The generated host maps the endpoint and JSON health check:</p>
        <Snippet file="QuickstartSnippet.cs" region="webhook-host" />
        <h2 id="_2-configure-token-and-secret">2. Configure token and secret</h2>
        <p>The webhook secret must be 1–256 characters from <code>A-Z</code>, <code>a-z</code>, <code>0-9</code>, <code>_</code> and <code>-</code>. Telegram sends it back in the <code>X-Telegram-Bot-Api-Secret-Token</code> header.</p>
        <CodeBlock lang="bash" :code="code2" />
        <p>Or run <code>dotnet user-secrets init</code> once and store the same values with <code>dotnet user-secrets set "Telegram:Token" "..."</code>, <code>dotnet user-secrets set "Telegram:Username" "my_bot"</code> and <code>dotnet user-secrets set "Telegram:WebhookSecret" "..."</code> instead of environment variables.</p>
        <h2 id="_3-test-the-endpoint-locally">3. Test the endpoint locally</h2>
        <p>Start the host with <code>dotnet run</code>. The commands above exported <code>Telegram__Token</code>, <code>Telegram__WebhookSecret</code> and <code>BOT_ID</code> from the token prefix, so this request uses your bot id and that secret. Send a sample update with <code>/noop</code>, which accepts the update without replying through Telegram:</p>
        <CodeBlock lang="bash" :code="code3" />
        <p>A <code>200 OK</code> means the secret passed and <code>/noop</code> ran. Try a wrong secret and you get <code>403</code>; omit the header and you get <code>401</code>. Check the JSON health report at <code>http://localhost:5080/health</code>.</p>
        <h2 id="_4-point-telegram-at-your-host">4. Point Telegram at your host</h2>
        <p>Telegram needs a public HTTPS URL. For local development, expose port 5080 with a tunnel such as <code>cloudflared</code> or <code>ngrok</code>, then register the webhook with Telegram. The bot id is the number before the colon in your token:</p>
        <CodeBlock lang="bash" :code="code4" />
        <p>Send <code>/start</code> to your bot in Telegram; the reply goes out through the bot client. To register the webhook from the host itself at startup, use <code>UseWebhookManagement</code>.</p>
        <Callout type="security" title="HTTPS and rotation">
        <p>Managed webhook URLs must be HTTPS, except for loopback URLs in <code>Development</code>. To rotate a secret without dropping updates, set <code>PreviousSecret</code> and <code>PreviousSecretExpiresAt</code> during the overlap window — see <NuxtLink to="/operations/webhooks/">Webhooks</NuxtLink>.</p>
        </Callout>
        <h2 id="_5-handle-timeouts-and-retries">5. Handle timeouts and retries</h2>
        <p>With <code>AckMode.AfterProcess</code>, Telegram retries every non-2xx response until it gives up; only a 2xx response acknowledges the update and stops retries. Set <code>HandlerTimeout</code> below Telegram's webhook timeout so slow handlers fail cleanly with <code>500</code>, and make handlers idempotent. For loss-tolerant, idempotent work, <code>AckMode.AfterEnqueue</code> buffers updates in memory and returns <code>200</code> immediately; a crash loses queued updates.</p>
        <h2 id="_6-next-steps">6. Next steps</h2>
        <ul>
            <li><NuxtLink to="/operations/webhooks/">Operations: webhooks</NuxtLink> — rotation, allowlists, concurrency and health</li>
            <li><NuxtLink to="/cookbook/">Cookbook</NuxtLink> — keyboards, media, payments and testing</li>
            <li><NuxtLink to="/operations/observability/">Observability</NuxtLink> — traces, metrics and dashboard examples</li>
        </ul>
    </DocPage>
</template>
