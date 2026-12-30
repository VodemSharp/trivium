<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "production-checklist", text: "Production checklist", depth: 2 },
    { id: "startup-behavior", text: "Startup behavior", depth: 2 },
    { id: "health-endpoint", text: "Health endpoint", depth: 2 },
    { id: "graceful-shutdown", text: "Graceful shutdown", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="operations"
        title="Operations overview"
        description="The production checklist for Trivium bots and links to configuration, webhooks, scaling and observability."
        :headings="headings"
    >
        <p>Trivium keeps the runtime small so operations stay explicit: no hidden database, no framework-managed state and fixed failure semantics. This section covers what you configure and monitor in production.</p>
        <h2 id="production-checklist">Production checklist</h2>
        <table>
            <thead>
                <tr>
                    <th>Area</th>
                    <th>What to settle before launch</th>
                    <th>Guide</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td>Configuration</td>
                    <td>Tokens and secrets from environment or a secret store; options validated at startup</td>
                    <td><NuxtLink to="/operations/configuration/">Configuration</NuxtLink></td>
                </tr>
                <tr>
                    <td>Webhooks</td>
                    <td>Public HTTPS URL, secret rotation window, optional IP allowlist, handler timeout, concurrency limit</td>
                    <td><NuxtLink to="/operations/webhooks/">Webhooks</NuxtLink></td>
                </tr>
                <tr>
                    <td>Scaling</td>
                    <td>One poller per bot, shared dedup and rate limiter for replicas, idempotent handlers</td>
                    <td><NuxtLink to="/operations/scaling/">Scaling</NuxtLink></td>
                </tr>
                <tr>
                    <td>Observability</td>
                    <td>OpenTelemetry exporter, dashboard panels, alerts on failures and queue depth, log redaction</td>
                    <td><NuxtLink to="/operations/observability/">Observability</NuxtLink></td>
                </tr>
                <tr>
                    <td>Security</td>
                    <td>Secret header validation, allowlist, guard model, callback data and log redaction</td>
                    <td>Webhooks + Observability</td>
                </tr>
            </tbody>
        </table>
        <h2 id="startup-behavior">Startup behavior</h2>
        <p>Startup validation runs before any transport starts. Missing or malformed tokens, duplicate bot ids, routes without handlers, routes scoped to unconfigured bots, and invalid webhook or webhook-management options fail fast with a <code>TriviumConfigurationException</code>. Configuration errors never include the token secret.</p>
        <h2 id="health-endpoint">Health endpoint</h2>
        <p>Register health checks and map the JSON endpoint:</p>
        <Snippet file="HostingExamplesSnippet.cs" region="health-endpoint" />
        <p>The report includes <code>trivium-bot-registry</code>, <code>trivium-bot-transports</code> and <code>trivium-bot-webhooks</code>. Polling bots report healthy while running, degraded after consecutive failures and unhealthy when stopped. Managed webhooks report registration and delivery errors via <code>GetWebhookInfo</code>; exceptions, secrets and webhook URLs never appear in the response.</p>
        <h2 id="graceful-shutdown">Graceful shutdown</h2>
        <p>On <code>SIGTERM</code> or <code>Ctrl+C</code>:</p>
        <ul>
            <li>polling stops intake, drains the in-flight update for up to <code>HostOptions.ShutdownTimeout</code>, then cancels its token;</li>
            <li>webhook hosts stop accepting requests, let in-flight requests finish within the host shutdown timeout, and drain the <code>AfterEnqueue</code> background queue;</li>
            <li>managed webhooks configured with <code>DeleteOnShutdown</code> are removed.</li>
        </ul>
        <p>Handlers receive the shutdown token and should flow it into their own I/O. Polling and queued webhook dispatch log when their shutdown drain exceeds the timeout; otherwise host shutdown handling applies.</p>
        <Callout type="note" title="No framework database">
        <p>Trivium ships no schema, migrations, stores or conversation state. The PostgreSQL and Redis samples are application references demonstrating the boundary: your code owns storage, migrations and retention.</p>
        </Callout>
    </DocPage>
</template>
