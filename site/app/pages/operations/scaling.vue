<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "delivery-semantics", text: "Delivery semantics", depth: 2 },
    { id: "retries-and-telegram-rate-limits", text: "Retries and Telegram rate limits", depth: 2 },
    { id: "outbound-rate-limiting", text: "Outbound rate limiting", depth: 2 },
    { id: "webhook-backpressure-and-timeouts", text: "Webhook backpressure and timeouts", depth: 2 },
    { id: "horizontal-scaling-model", text: "Horizontal scaling model", depth: 2 },
    { id: "broadcast", text: "Broadcast", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="operations/scaling"
        title="Scaling and resilience"
        description="Retries, outbound rate limiting, shared deduplication, webhook backpressure and the horizontal scaling model."
        :headings="headings"
    >
        <p>Trivium's defaults are safe for a single process. Scaling horizontally is an explicit application decision: share deduplication and outbound rate-limit state, keep one poller per bot, and make handlers idempotent.</p>
        <h2 id="delivery-semantics">Delivery semantics</h2>
        <p>Telegram delivers updates at least once. Without deduplication, both polling and webhooks can run a handler more than once after retries, crashes or network ambiguity.</p>
        <ul>
            <li><strong>Deduplication is an ingress filter</strong>, enabled for every transport with <code>AddDeduplication()</code>. It keeps in-flight and recently completed update ids per bot. Completed duplicates are acknowledged; in-progress duplicates are deferred so Telegram retries later.</li>
            <li><strong>Abandon on failure.</strong> The dispatcher abandons a claim when a handler fails or is cancelled, so the retry is accepted. The webhook endpoint abandons the claim when its enqueue queue rejects the update.</li>
            <li><strong>Backends degrade to duplicates, never to lost updates.</strong> An outage in a shared dedup backend causes duplicate delivery, not dropped updates.</li>
        </ul>
        <Callout type="warning" title="Idempotency is still required">
        <p>Deduplication shortens the duplicate window; it is not a transaction. A crash after a side effect but before marking the update complete, a backend outage, or a dedup entry evicted under capacity pressure can still deliver twice. Make handler side effects idempotent.</p>
        </Callout>
        <h2 id="retries-and-telegram-rate-limits">Retries and Telegram rate limits</h2>
        <ul>
            <li><strong>Telegram.Bot 429 retry:</strong> <code>WithTooManyRequestsRetry(retryCount: 3, retryThreshold: TimeSpan.FromSeconds(60))</code> waits and retries automatically when <code>retry_after</code> is at or below the threshold. Larger delays or exhausted retries surface as <code>ApiRequestException</code>.</li>
            <li><strong>Polling backoff:</strong> transient errors back off exponentially from 1 s to 60 s with up to 20% jitter; <code>429</code> honours <code>retry_after</code> (at least 1 s); <code>401</code>/<code>403</code>/<code>409</code> hold at 60 s and open the circuit breaker after three consecutive failures, requesting host shutdown.</li>
            <li><strong>Webhook behaviour:</strong> an in-flight handler failure returns <code>500</code> with advisory <code>Retry-After</code> so Telegram retries later; <code>Defer</code> returns <code>409</code>; saturation returns <code>503</code>.</li>
        </ul>
        <h2 id="outbound-rate-limiting">Outbound rate limiting</h2>
        <p>Register the optional package (defaults and option names are in <NuxtLink to="/operations/configuration/">Configuration</NuxtLink>):</p>
        <Snippet file="HostingExamplesSnippet.cs" region="rate-limiting" />
        <ul>
            <li>The client decorator asks the limiter before <strong>every</strong> Bot API call through <code>ITelegramBotClient</code> — sends, edits, actions and downloads.</li>
            <li>Requests wait asynchronously in a bounded queue (per bot in the default in-memory limiter); a request that cannot enter throws <code>TriviumRateLimitException</code> before reaching Telegram.</li>
            <li>Limits are per bot: defaults match Telegram's free guidelines (~30 requests/second aggregate, 1/second per private chat, 20/minute per group; raise the aggregate to 1000 for paid broadcasts). Negative chat ids and username targets use the group window; calls without a chat target use only the aggregate window.</li>
            <li>Register a shared limiter with <code>AddOutboundRateLimiting&lt;MySharedLimiter&gt;()</code>. The Redis sample uses atomic Lua sorted-set windows; <code>QueueLimit</code> stays per process while the shared windows enforce the budget across instances.</li>
        </ul>
        <h2 id="webhook-backpressure-and-timeouts">Webhook backpressure and timeouts</h2>
        <p>Tune <code>ConcurrencyLimit</code>, <code>HandlerTimeout</code>, <code>AckMode.AfterEnqueue</code>, <code>QueueCapacity</code> and <code>RetryAfterSeconds</code> for webhook replicas; their defaults and response codes are documented in <NuxtLink to="/operations/webhooks/">Webhooks</NuxtLink> and <NuxtLink to="/operations/configuration/">Configuration</NuxtLink>.</p>
        <h2 id="horizontal-scaling-model">Horizontal scaling model</h2>
        <ul>
            <li><strong>Vertical first.</strong> One process handles many bots; per-bot clients, scopes, health checks and options isolate them.</li>
            <li><strong>One poller per bot.</strong> Two pollers on the same token receive <code>409</code> and eventually open the circuit breaker. Run a single active poller or move the bot to webhooks for multi-replica deployments.</li>
            <li><strong>Webhook replicas</strong> can scale behind a load balancer when every replica shares <code>IUpdateDeduplicator</code> (Redis sample), <code>IOutboundRateLimiter</code> (Redis sample) and an application store for conversation state.</li>
            <li><strong>AfterEnqueue is process-local.</strong> Queued updates live in one replica's memory and are lost on crash; use <code>AfterProcess</code> or an application-owned durable queue/outbox for durable work.</li>
        </ul>
        <h2 id="broadcast">Broadcast</h2>
        <p>Trivium ships no broadcast helper. Sending to many chats stays application code over <code>ITelegramBotClient</code>, paired with the outbound limiter:</p>
        <ul>
            <li>Let the limiter bound aggregate and per-chat rates; throttle with <code>Task.Delay</code> on <code>TimeProvider</code> and flow cancellation into every send and record write.</li>
            <li>Persist per-recipient delivery records keyed by broadcast id and chat id so a rerun is idempotent and resumable.</li>
            <li>Classify per-recipient failures (<code>400</code>/<code>403</code> vs transient), never blindly retry non-idempotent sends, and use a shared limiter for multiple broadcaster replicas.</li>
        </ul>
    </DocPage>
</template>
