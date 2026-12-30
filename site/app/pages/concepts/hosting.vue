<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "registration", text: "Registration", depth: 2 },
    { id: "multi-bot-hosts", text: "Multi-bot hosts", depth: 2 },
    { id: "polling", text: "Polling", depth: 2 },
    { id: "webhooks", text: "Webhooks", depth: 2 },
    { id: "command-synchronization", text: "Command synchronization", depth: 2 },
    { id: "health-checks", text: "Health checks", depth: 2 },
    { id: "persistence-boundary", text: "Persistence boundary", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="concepts/hosting"
        title="Hosting and delivery"
        description="Polling, webhooks, multi-bot isolation, command sync, health checks and the persistence boundary."
        :headings="headings"
    >
        <p><code>Trivium.Hosting</code> owns registration, bot options, the bot registry, polling, command sync, webhook management, health checks and logging. <code>Trivium.AspNetCore</code> adds the ASP.NET Core webhook endpoint and JSON health writer.</p>
        <h2 id="registration">Registration</h2>
        <p>Register the generated <code>TriviumApplication</code> once and declare each bot with the fluent builder:</p>
        <Snippet file="HostingSnippet.cs" title="HostingSnippet.cs" filename="hosting and transports" />
        <p><code>AddTrivium</code> validates configuration before any transport starts and throws <code>TriviumConfigurationException</code> for missing tokens, duplicate bot ids, routes without handlers or with unknown bot scopes, and invalid webhook or management options. Missing configuration never becomes a per-update failure.</p>
        <p><code>UseTestEnvironment()</code> switches the bot client to Telegram's <code>/test/</code> endpoints for test bots.</p>
        <h2 id="multi-bot-hosts">Multi-bot hosts</h2>
        <p>One process can host many bots:</p>
        <ul>
            <li><code>IBotRegistry</code> is immutable after startup. Adding or removing bots requires a restart.</li>
            <li>Routes are global unless narrowed with <code>[Bot("name")]</code>. A method-level <code>[Bot]</code> replaces the class-level scope.</li>
            <li><code>ITelegramBotClient</code> and <code>IUpdateDispatcher</code> are keyed singletons per bot.</li>
            <li><code>ctx.BotInfo</code> and the scoped <code>IBotContextAccessor</code> expose the current bot's name, id and username so application storage can partition by bot id.</li>
            <li>Transports are independent: one bot can poll while another uses a webhook.</li>
            <li><code>IBotLifecycle</code> can start, stop and restart an individual polling bot without stopping the host.</li>
        </ul>
        <h2 id="polling">Polling</h2>
        <ul>
            <li>One restartable hosted service per polling bot dispatches updates sequentially. The offset is not persisted; <code>Dispatched</code>, <code>Acknowledged</code> and <code>Failed</code> advance it, while <code>Deferred</code> holds it and backs off.</li>
            <li>Transient errors back off from 1 s to 60 s with jitter; <code>429</code> honours <code>retry_after</code>. After three consecutive persistent <code>401</code>/<code>403</code>/<code>409</code> failures, the circuit breaker opens and requests host shutdown.</li>
            <li>Shutdown stops intake, drains the in-flight update up to <code>HostOptions.ShutdownTimeout</code>, then cancels its token.</li>
        </ul>
        <p>See <NuxtLink to="/operations/scaling/">Scaling and resilience</NuxtLink> for backoff and retry details.</p>
        <h2 id="webhooks">Webhooks</h2>
        <p>Webhook bots use an ASP.NET Core host:</p>
        <Snippet file="HostingExamplesSnippet.cs" region="webhook" />
        <ul>
            <li><code>WebhookOptions.Secret</code> is required at startup. Requests must carry the matching <code>X-Telegram-Bot-Api-Secret-Token</code> header, be <code>application/json</code>, and stay within the body and JSON-depth limits.</li>
            <li><code>AckMode.AfterProcess</code> runs the handler inline and maps failures, defers and concurrency limits to <code>500</code>, <code>409</code> and <code>503</code>; <code>HandlerTimeout</code> cancels the handler token without using the HTTP request abort token.</li>
            <li><code>AckMode.AfterEnqueue</code> acknowledges early through a bounded in-memory queue. The queue is lost on crash — use it only for loss-tolerant, idempotent work.</li>
            <li><code>UseWebhookManagement</code> registers and deletes the Telegram webhook; rotation and allowlists are covered in <NuxtLink to="/operations/webhooks/">Webhooks</NuxtLink>.</li>
        </ul>
        <h2 id="command-synchronization">Command synchronization</h2>
        <p><code>WithCommandSync(CommandSyncMode.MissingOnly | Replace)</code> is opt-in and runs after identity resolution, before transports start. The generated manifest comes from <code>[CommandDescription]</code>, <code>[CommandOrder]</code>, <code>[CommandHidden]</code>, <code>[CommandScope]</code> and <code>[CommandEphemeral]</code> attributes; <code>MissingOnly</code> appends missing commands and <code>Replace</code> sets the exact manifest. A failing scope logs a warning and does not stop the bot.</p>
        <h2 id="health-checks">Health checks</h2>
        <Snippet file="HostingExamplesSnippet.cs" region="health" />
        <p>Three aggregate checks are registered with the <code>trivium</code> and <code>ready</code> tags; each check's response data is keyed by bot name:</p>
        <ul>
            <li><code>trivium-bot-registry</code> — configured bots and their transports;</li>
            <li><code>trivium-bot-transports</code> — each polling bot's running state and consecutive failures (healthy, degraded after consecutive failures, unhealthy when stopped); webhook and disabled bots are listed as unmonitored;</li>
            <li><code>trivium-bot-webhooks</code> — <code>GetWebhookInfo</code> status for managed webhooks, including registration, pending updates and the last delivery error.</li>
        </ul>
        <p>Failure descriptions are sanitized classifications; health responses never include exceptions, tokens or URLs.</p>
        <h2 id="persistence-boundary">Persistence boundary</h2>
        <p>Trivium never opens a database connection and ships no schema, store, migrator or state API. Deduplication and rate limiting hold ephemeral coordination state only. Conversation state belongs to your application, partitioned by <code>bot_id</code>, <code>user_id</code>, <code>chat_id</code> and a state key, with an ordinary <code>IUpdateGuard</code> gating stateful routes.</p>
        <Callout type="tip" title="Production operations">
        <p>Continue with the <NuxtLink to="/operations/">Operations</NuxtLink> guides for configuration, webhook rotation and dashboards.</p>
        </Callout>
    </DocPage>
</template>
