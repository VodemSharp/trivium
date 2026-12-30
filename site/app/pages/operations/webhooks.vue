<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "endpoint-setup", text: "Endpoint setup", depth: 2 },
    { id: "secret-validation-and-rotation", text: "Secret validation and rotation", depth: 2 },
    { id: "registering-the-webhook", text: "Registering the webhook", depth: 2 },
    { id: "optional-ip-allowlist", text: "Optional IP allowlist", depth: 2 },
    { id: "request-limits-and-response-codes", text: "Request limits and response codes", depth: 2 },
    { id: "health-checks", text: "Health checks", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="operations/webhooks"
        title="Webhooks"
        description="Register and rotate webhook secrets, harden the endpoint, tune backpressure and monitor webhook health."
        :headings="headings"
    >
        <p>A Trivium webhook is an ASP.NET Core endpoint at <code>/trivium/bots/{botId}/updates</code> (customizable through <code>MapTriviumWebhook</code>). Every request is authenticated by secret before dispatch; request limits and a concurrency gate protect the process.</p>
        <h2 id="endpoint-setup">Endpoint setup</h2>
        <Snippet file="HostingExamplesSnippet.cs" region="webhook-endpoints" />
        <p><code>AddTriviumWebhook()</code> must be called after <code>AddTrivium</code>; it also registers the OpenAPI API description provider, and it is required when a bot uses <code>AckMode.AfterEnqueue</code> or a concurrency gate. <code>MapTriviumWebhook</code> returns an endpoint convention builder, so you can compose it with route groups, authorization policies and rate limiting:</p>
        <Snippet file="WebhookSnippet.cs" title="WebhookSnippet.cs" filename="rotation, management and route groups" />
        <p>The endpoint declares its 200/400/401/403/404/409/413/415/500/503 responses as OpenAPI metadata. Add <code>Microsoft.AspNetCore.OpenApi</code>, call <code>AddOpenApi()</code> and <code>MapOpenApi()</code> to publish the document.</p>
        <h2 id="secret-validation-and-rotation">Secret validation and rotation</h2>
        <ul>
            <li><code>WebhookOptions.Secret</code> is required at startup. Telegram sends it in <code>X-Telegram-Bot-Api-Secret-Token</code>.</li>
            <li>Missing or empty header → <code>401</code>; mismatched secret → <code>403</code>. Both stop before routing or dispatch.</li>
            <li>Comparison uses <code>CryptographicOperations.FixedTimeEquals</code>. The provided secret is never logged.</li>
            <li>Rotation: set <code>Secret</code> to the new value and <code>PreviousSecret</code> + <code>PreviousSecretExpiresAt</code> to the old value with an explicit UTC deadline. Both old and new secrets are accepted until the deadline; every accepted old secret is logged at information level without the secret value.</li>
        </ul>
        <Callout type="security" title="Rotation order">
        <ol>
            <li>Deploy the host with <code>Secret</code> set to the new value and <code>PreviousSecret</code> set to the current value with a future UTC <code>PreviousSecretExpiresAt</code> deadline, so both secrets are accepted.</li>
            <li>Update Telegram (<code>setWebhook</code> or webhook management with <code>OverwriteExisting = true</code>) to send the new secret.</li>
            <li>Wait until you see no more accepted old-secret requests and the deadline has passed.</li>
            <li>Remove <code>PreviousSecret</code> and <code>PreviousSecretExpiresAt</code> in the next deploy.</li>
        </ol>
        </Callout>
        <h2 id="registering-the-webhook">Registering the webhook</h2>
        <p>Opt-in <code>UseWebhookManagement</code> registers the webhook at startup with the URL, current secret and generated allowed updates (or an explicit <code>AllowedUpdates</code> override). With the default <code>OverwriteExisting = false</code>, it reads <code>GetWebhookInfo</code> first and only calls <code>SetWebhook</code> when no webhook exists; set <code>OverwriteExisting = true</code> to call <code>SetWebhook</code> unconditionally.</p>
        <table class="options-table">
            <thead>
                <tr>
                    <th>Option</th>
                    <th>Default</th>
                    <th>Behavior</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td><code>Url</code></td>
                    <td>required</td>
                    <td>Absolute HTTPS URL; loopback HTTP is allowed only in <code>Development</code></td>
                </tr>
                <tr>
                    <td><code>OverwriteExisting</code></td>
                    <td><code>false</code></td>
                    <td><code>false</code>: read <code>GetWebhookInfo</code>, register only if none exists, adopt same URL, leave other URLs; <code>true</code>: call <code>SetWebhook</code> unconditionally</td>
                </tr>
                <tr>
                    <td><code>AllowedUpdates</code></td>
                    <td>null</td>
                    <td>Null uses the generated per-bot allowed-update set</td>
                </tr>
                <tr>
                    <td><code>DropPendingUpdates</code></td>
                    <td><code>false</code></td>
                    <td>Drop pending updates when setting/deleting the webhook</td>
                </tr>
                <tr>
                    <td><code>MaxConnections</code></td>
                    <td>null</td>
                    <td>Telegram limit 1–100 when set</td>
                </tr>
                <tr>
                    <td><code>DeleteOnShutdown</code></td>
                    <td><code>false</code></td>
                    <td>Delete the managed webhook on shutdown; a webhook pointing at another URL is never deleted</td>
                </tr>
                <tr>
                    <td><code>IpAddress</code></td>
                    <td>null</td>
                    <td>Fixed IP Telegram should use instead of DNS</td>
                </tr>
                <tr>
                    <td><code>CertificatePath</code></td>
                    <td>null</td>
                    <td>Public key certificate for a self-signed webhook</td>
                </tr>
            </tbody>
        </table>
        <h2 id="optional-ip-allowlist">Optional IP allowlist</h2>
        <p><code>AllowedNetworks</code> is defense-in-depth behind the secret. Add Telegram's networks, for example <code>IPNetwork.Parse("149.154.160.0/20")</code>. After the secret passes, an address outside every configured network receives <code>403</code>. The check uses the direct connection remote address; behind a proxy configure <code>ForwardedHeadersMiddleware</code> with trusted proxies or networks first. The allowlist never replaces the secret.</p>
        <h2 id="request-limits-and-response-codes">Request limits and response codes</h2>
        <p>Telegram retries delivery for every non-2xx response until it gives up; only a 2xx response acknowledges the update. Deterministic rejections such as <code>400</code>, <code>401</code>, <code>403</code>, <code>404</code>, <code>413</code> and <code>415</code> therefore still consume Telegram's retry attempts and must be fixed in configuration or input rather than treated as delivered.</p>
        <table>
            <thead>
                <tr>
                    <th>Situation</th>
                    <th>Status</th>
                    <th>Meaning</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td>Success, no route, or denied guard</td>
                    <td><code>200</code></td>
                    <td>Acknowledged; retries stop</td>
                </tr>
                <tr>
                    <td>Malformed JSON or JSON deeper than <code>MaxJsonDepth</code></td>
                    <td><code>400</code></td>
                    <td>Rejected; fix the payload or JSON-depth limit</td>
                </tr>
                <tr>
                    <td>Missing/empty secret</td>
                    <td><code>401</code></td>
                    <td>Rejected; fix the configured secret</td>
                </tr>
                <tr>
                    <td>Wrong secret or blocked source IP</td>
                    <td><code>403</code></td>
                    <td>Rejected; fix the secret or allowlist</td>
                </tr>
                <tr>
                    <td>Unknown bot, non-webhook bot, bad bot id</td>
                    <td><code>404</code></td>
                    <td>Rejected; fix the webhook URL and bot id</td>
                </tr>
                <tr>
                    <td>Ingress <code>Defer</code> or in-progress duplicate</td>
                    <td><code>409</code></td>
                    <td>Retry later; advisory <code>Retry-After</code> sent</td>
                </tr>
                <tr>
                    <td>Body larger than <code>MaxBodySizeBytes</code></td>
                    <td><code>413</code></td>
                    <td>Rejected; raise the limit or reduce the body</td>
                </tr>
                <tr>
                    <td>Unsupported content type</td>
                    <td><code>415</code></td>
                    <td>Rejected; send <code>application/json</code></td>
                </tr>
                <tr>
                    <td>Handler failure or timeout (<code>AfterProcess</code>)</td>
                    <td><code>500</code></td>
                    <td>Failed; retry later; advisory <code>Retry-After</code> sent</td>
                </tr>
                <tr>
                    <td>Concurrency gate or full enqueue queue</td>
                    <td><code>503</code></td>
                    <td>Saturated; retry later; advisory <code>Retry-After</code> sent</td>
                </tr>
            </tbody>
        </table>
        <p><code>AckMode.AfterEnqueue</code> accepts ingress filters in the request path, enqueues into a bounded in-memory channel and returns <code>200</code> before processing. A crash loses queued updates; use it only for loss-tolerant, idempotent handlers. A queued update that fails or times out is logged and dropped.</p>
        <h2 id="health-checks">Health checks</h2>
        <p><code>MapTriviumHealth()</code> returns JSON. Managed webhook bots are checked with <code>GetWebhookInfo</code>; the report includes <code>registered</code>, <code>pendingUpdates</code>, <code>maxConnections</code>, <code>lastErrorAt</code> and <code>lastError</code> fields without secrets or URLs. A failed query makes the check unhealthy; a missing registration or delivery error degrades it.</p>
    </DocPage>
</template>
