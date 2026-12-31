<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "the-three-ideas", text: "The three ideas", depth: 2 },
    { id: "_1-attributes-are-the-route-table", text: "1. Attributes are the route table", depth: 3 },
    { id: "_2-each-update-gets-one-scope", text: "2. Each update gets one scope", depth: 3 },
    { id: "_3-transports-share-one-ingress-seam", text: "3. Transports share one ingress seam", depth: 3 },
    { id: "what-trivium-ships", text: "What Trivium ships", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="concepts"
        title="Concepts overview"
        description="The mental model behind Trivium: one update, one route, one handler, compiled at build time."
        :headings="headings"
    >
        <p>Trivium is the application layer around Telegram.Bot. Telegram.Bot still talks to Telegram; Trivium decides <strong>which handler runs for an update</strong>, <strong>what services and cancellation token that handler sees</strong>, and <strong>how the update is acknowledged</strong> by polling or a webhook.</p>
        <p>If you remember one rule, remember this: <strong>one update lands on exactly one handler, and the route table is generated at build time.</strong></p>
        <PipelineDiagram />
        <h2 id="the-three-ideas">The three ideas</h2>
        <h3 id="_1-attributes-are-the-route-table">1. Attributes are the route table</h3>
        <p>You declare handlers with attributes on ordinary C# methods:</p>
        <Snippet file="RoutingSnippet.cs" region="concept-start" />
        <p>The source generator reads those attributes during compilation and emits the route table, a direct-call invoker, DI registrations, the command manifest and the per-bot allowed-update set. There is no runtime assembly scanning and no reflection in the dispatch path.</p>
        <h3 id="_2-each-update-gets-one-scope">2. Each update gets one scope</h3>
        <p>When a route matches, the dispatcher creates a DI scope and a <code>TriviumContext</code>. Guards run, then middleware, then the generated handler call. Scoped services live and die with that update. The resolved envelope carries typed identifiers for the bot, actor, chat, update id and update kind, so handlers do not need to re-parse raw payloads.</p>
        <h3 id="_3-transports-share-one-ingress-seam">3. Transports share one ingress seam</h3>
        <p>Polling, webhooks and in-process test dispatch all pass through the same pipeline. Ingress filters (such as deduplication) run before routing. A filter returns one of three outcomes:</p>
        <table>
            <thead>
                <tr>
                    <th>Outcome</th>
                    <th>Meaning</th>
                    <th>Webhook response</th>
                    <th>Polling behaviour</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td><code>Continue</code></td>
                    <td>Dispatch the update</td>
                    <td>Handler outcome (<code>200 OK</code> on success, <code>500</code> on failure; <code>AfterEnqueue</code> returns <code>200</code> before processing)</td>
                    <td>Advances offset after dispatch</td>
                </tr>
                <tr>
                    <td><code>Acknowledge</code></td>
                    <td>Already handled elsewhere; stop cleanly</td>
                    <td><code>200 OK</code></td>
                    <td>Advances offset without dispatch</td>
                </tr>
                <tr>
                    <td><code>Defer</code></td>
                    <td>Cannot run now; retry later</td>
                    <td><code>409 Conflict</code></td>
                    <td>Holds offset; backs off and retries</td>
                </tr>
            </tbody>
        </table>
        <p>Because the outcome is generic, deduplication, maintenance switches and rate gates use the same contract without transports knowing about them.</p>
        <Callout type="note" title="Polling offset">
            <p>Telegram's <code>getUpdates</code> offset is the id of the next update to fetch. After <code>Continue</code> or <code>Acknowledge</code>, polling advances it to <code>update.id + 1</code>. On <code>Defer</code>, it holds <code>update.id</code>, backs off exponentially, and re-reads the same update. The offset lives in Telegram, not in Trivium.</p>
        </Callout>
        <h2 id="what-trivium-ships">What Trivium ships</h2>
        <table>
            <thead>
                <tr>
                    <th>Package</th>
                    <th>What it gives you</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td><code>Trivium</code></td>
                    <td>Attributes, contexts, routing, guards, middleware, ingress seam, telemetry</td>
                </tr>
                <tr>
                    <td><code>Trivium.Generators</code></td>
                    <td>Compile-time route table, invokers, DI map and command manifest</td>
                </tr>
                <tr>
                    <td><code>Trivium.Hosting</code></td>
                    <td><code>AddTrivium</code>, polling, multi-bot hosting, command sync, health checks, logging</td>
                </tr>
                <tr>
                    <td><code>Trivium.AspNetCore</code></td>
                    <td><code>MapTriviumWebhook</code>, webhook ingress hardening and JSON health endpoint</td>
                </tr>
                <tr>
                    <td><code>Trivium.Deduplication</code></td>
                    <td>Deduplication ingress filter and a bounded in-memory deduplicator</td>
                </tr>
                <tr>
                    <td><code>Trivium.RateLimiting</code></td>
                    <td>Telegram-aware in-memory outbound limiter with aggregate, chat and group windows</td>
                </tr>
                <tr>
                    <td><code>Trivium.OpenTelemetry</code></td>
                    <td><code>WithTriviumInstrumentation()</code> to wire the Trivium source and meter</td>
                </tr>
                <tr>
                    <td><code>Trivium.Testing</code></td>
                    <td><code>UpdateBuilder</code>, <code>FakeTelegramBotClient</code> and <code>TriviumTestHost</code></td>
                </tr>
            </tbody>
        </table>
        <p>Data persistence is deliberately absent. Conversation state, shared deduplication and shared rate-limit backends are application code; the samples show production-shaped patterns for PostgreSQL and Redis.</p>
        <Callout type="tip" title="Where to go next">
        <p>Read <NuxtLink to="/concepts/how-it-works/">How it works</NuxtLink> for the full pipeline, <NuxtLink to="/concepts/routing/">Routing model</NuxtLink> for matching rules and guards, and <NuxtLink to="/concepts/hosting/">Hosting and delivery</NuxtLink> for transports and multi-bot hosts.</p>
        </Callout>
    </DocPage>
</template>
