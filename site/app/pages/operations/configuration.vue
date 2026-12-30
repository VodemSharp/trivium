<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "host-registration", text: "Host registration", depth: 2 },
    { id: "bot-builder-options", text: "Bot builder options", depth: 2 },
    { id: "webhook-options", text: "Webhook options", depth: 2 },
    { id: "deduplication-options", text: "Deduplication options", depth: 2 },
    { id: "outbound-rate-limit-options", text: "Outbound rate limit options", depth: 2 },
    { id: "telemetry-options", text: "Telemetry options", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="operations/configuration"
        title="Configuration"
        description="Host, transport, resilience and telemetry options with defaults and validation rules."
        :headings="headings"
    >
        <p>Trivium has no configuration schema of its own. Bind your own options classes from <code>appsettings.json</code>, environment variables or a secret store, then configure <code>AddTrivium</code> with the fluent builder.</p>
        <h2 id="host-registration">Host registration</h2>
        <Snippet file="HostingSnippet.cs" title="HostingSnippet.cs" filename="bots, resilience and telemetry" />
        <h2 id="bot-builder-options">Bot builder options</h2>
        <table>
            <thead>
                <tr>
                    <th>Method</th>
                    <th>Purpose</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td><code>UsePolling()</code></td>
                    <td>Receive updates through long polling</td>
                </tr>
                <tr>
                    <td><code>UseWebhook(Action&lt;WebhookOptions&gt;)</code></td>
                    <td>Receive updates through the ASP.NET Core endpoint; <code>Secret</code> is required</td>
                </tr>
                <tr>
                    <td><code>UseWebhookManagement(Action&lt;...&gt;)</code></td>
                    <td>Register and optionally delete the Telegram webhook at startup/shutdown</td>
                </tr>
                <tr>
                    <td><code>UseTestEnvironment()</code></td>
                    <td>Route Bot API calls through Telegram's test environment (<code>/test/</code> endpoints) with a test bot</td>
                </tr>
                <tr>
                    <td><code>UseNone()</code></td>
                    <td>Explicitly disable a bot without removing its configuration</td>
                </tr>
                <tr>
                    <td><code>WithToken(string)</code></td>
                    <td>Set the <code>&lt;bot id&gt;:&lt;secret&gt;</code> token; missing or malformed tokens fail startup</td>
                </tr>
                <tr>
                    <td><code>WithUsername(string)</code></td>
                    <td>Set the canonical username; without it the host resolves it with <code>GetMe</code></td>
                </tr>
                <tr>
                    <td><code>WithCommandSync(mode, params scopes)</code></td>
                    <td>Synchronize the generated command manifest at startup</td>
                </tr>
                <tr>
                    <td><code>WithCommandLanguages(params codes)</code></td>
                    <td>Add languages resolved by <code>ICommandDescriptionLocalizer</code></td>
                </tr>
                <tr>
                    <td><code>WithTooManyRequestsRetry(count, span)</code></td>
                    <td>Telegram.Bot automatic 429 retry count and <code>retry_after</code> threshold</td>
                </tr>
            </tbody>
        </table>
        <p>Defaults: <code>WithTooManyRequestsRetry</code> retries three times for <code>retry_after</code> up to 60 seconds. Command sync defaults to <code>CommandSyncMode.None</code> so startup never overwrites manual Telegram configuration. Call <code>WithCommandLanguages</code> after <code>WithCommandSync</code>; a later <code>WithCommandSync</code> replaces the command sync options and discards earlier languages.</p>
        <Callout type="warning" title="Configuration errors fail startup">
        <p>Empty or duplicate bot names throw <code>ArgumentException</code> from <code>AddBot</code>. <code>AddTrivium</code> throws <code>TriviumConfigurationException</code> for missing/duplicate bot ids, missing tokens, a bot without a transport, missing webhook secrets, invalid rotation pairs, webhook management on a non-webhook bot and invalid management URL syntax or connection values; webhook management validates HTTPS and certificate access during startup.</p>
        </Callout>
        <h2 id="webhook-options">Webhook options</h2>
        <table class="options-table">
            <thead>
                <tr>
                    <th>Option</th>
                    <th>Default</th>
                    <th>Notes</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td><code>Secret</code></td>
                    <td>required</td>
                    <td>1–256 chars from <code>A-Z a-z 0-9 _ -</code>; compared in constant time</td>
                </tr>
                <tr>
                    <td><code>PreviousSecret</code></td>
                    <td><code>null</code></td>
                    <td>Accepted only until <code>PreviousSecretExpiresAt</code>; set both properties together</td>
                </tr>
                <tr>
                    <td><code>PreviousSecretExpiresAt</code></td>
                    <td><code>null</code></td>
                    <td>Explicit UTC instant; required when <code>PreviousSecret</code> is set</td>
                </tr>
                <tr>
                    <td><code>AllowedNetworks</code></td>
                    <td>empty</td>
                    <td>Defense-in-depth IP allowlist behind the secret; empty accepts every address</td>
                </tr>
                <tr>
                    <td><code>MaxBodySizeBytes</code></td>
                    <td>1 MiB</td>
                    <td>Larger bodies return <code>413</code>; a stricter server limit is kept</td>
                </tr>
                <tr>
                    <td><code>MaxJsonDepth</code></td>
                    <td>64 (1–1024)</td>
                    <td>Deeper JSON returns <code>400</code> before dispatch</td>
                </tr>
                <tr>
                    <td><code>AckMode</code></td>
                    <td><code>AfterProcess</code></td>
                    <td><code>AfterEnqueue</code> acknowledges before processing and is lossy on crash</td>
                </tr>
                <tr>
                    <td><code>QueueCapacity</code></td>
                    <td>1000</td>
                    <td>Bounded in-memory queue for <code>AfterEnqueue</code>; full queue returns <code>503</code></td>
                </tr>
                <tr>
                    <td><code>ConcurrencyLimit</code></td>
                    <td>0 (unlimited)</td>
                    <td><code>AfterProcess</code> concurrency gate; saturated requests return <code>503</code> with <code>Retry-After</code></td>
                </tr>
                <tr>
                    <td><code>HandlerTimeout</code></td>
                    <td>none</td>
                    <td>Cancels the handler token; <code>AfterProcess</code> returns <code>500</code>, queued updates log and drop</td>
                </tr>
                <tr>
                    <td><code>RetryAfterSeconds</code></td>
                    <td>1</td>
                    <td>Advisory <code>Retry-After</code> header for <code>409</code>, <code>500</code>, <code>503</code>; <code>0</code> omits it</td>
                </tr>
            </tbody>
        </table>
        <h2 id="deduplication-options">Deduplication options</h2>
        <p>Register with <code>builder.Services.AddDeduplication();</code> after <code>AddTrivium</code>. Defaults:</p>
        <table class="options-table">
            <thead>
                <tr>
                    <th>Option</th>
                    <th>Default</th>
                    <th>Meaning</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td><code>Lease</code></td>
                    <td>5 minutes</td>
                    <td>In-flight claim duration; set above <code>HandlerTimeout</code></td>
                </tr>
                <tr>
                    <td><code>Window</code></td>
                    <td>7 days</td>
                    <td>How long completed update ids are remembered</td>
                </tr>
                <tr>
                    <td><code>Capacity</code></td>
                    <td>100,000</td>
                    <td>In-memory entry cap; the entry with the earliest expiry is evicted</td>
                </tr>
            </tbody>
        </table>
        <p>Use <code>AddDeduplication&lt;MySharedBackend&gt;()</code> to replace the in-memory implementation with application code. Call it after <code>AddDeduplication()</code> when both appear; the custom registration replaces the previous implementation.</p>
        <h2 id="outbound-rate-limit-options">Outbound rate limit options</h2>
        <p>Register with <code>builder.Services.AddOutboundRateLimiting();</code>. Defaults follow Telegram's free broadcast guidelines:</p>
        <table class="options-table">
            <thead>
                <tr>
                    <th>Option</th>
                    <th>Default</th>
                    <th>Meaning</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td><code>AggregateLimit</code></td>
                    <td>30</td>
                    <td>Outbound calls per bot per <code>AggregatePeriod</code> (raise to 1000 for paid broadcasts)</td>
                </tr>
                <tr>
                    <td><code>AggregatePeriod</code></td>
                    <td>1 second</td>
                    <td>Aggregate sliding window</td>
                </tr>
                <tr>
                    <td><code>PrivateChatLimit</code></td>
                    <td>1</td>
                    <td>Calls to one private chat per <code>PrivateChatPeriod</code></td>
                </tr>
                <tr>
                    <td><code>PrivateChatPeriod</code></td>
                    <td>1 second</td>
                    <td>Private-chat window</td>
                </tr>
                <tr>
                    <td><code>GroupLimit</code></td>
                    <td>20</td>
                    <td>Calls to one group/supergroup/channel per <code>GroupPeriod</code></td>
                </tr>
                <tr>
                    <td><code>GroupPeriod</code></td>
                    <td>1 minute</td>
                    <td>Group window</td>
                </tr>
                <tr>
                    <td><code>QueueLimit</code></td>
                    <td>100</td>
                    <td>Waiting requests per bot in the default in-memory limiter; <code>0</code> rejects immediately</td>
                </tr>
            </tbody>
        </table>
        <p>Invalid options fail startup with <code>TriviumConfigurationException</code>. Expired per-chat windows are cleaned up automatically, so memory is bounded by chats active within their rate-limit windows. Use <code>AddOutboundRateLimiting&lt;MySharedLimiter&gt;()</code> for a distributed backend.</p>
        <h2 id="telemetry-options">Telemetry options</h2>
        <p><code>services.AddOpenTelemetry().WithTriviumInstrumentation()</code> adds the <code>Trivium</code> activity source and meter to the OpenTelemetry pipeline. Exporters and sampling are your OpenTelemetry configuration. Trivium logs are structured and scoped with <code>BotId</code>, <code>BotName</code>, <code>UpdateId</code>, <code>UpdateKind</code> and <code>Route</code>; message content and secrets are never logged by default. See <NuxtLink to="/operations/observability/">Observability</NuxtLink> for metric names, activities and dashboards.</p>
    </DocPage>
</template>
