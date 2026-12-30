<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "register-instrumentation", text: "Register instrumentation", depth: 2 },
    { id: "one-update-one-trace", text: "One update, one trace", depth: 2 },
    { id: "application-spans", text: "Application spans", depth: 3 },
    { id: "metrics", text: "Metrics", depth: 2 },
    { id: "dashboard-examples", text: "Dashboard examples", depth: 2 },
    { id: "logs", text: "Logs", depth: 2 },
    { id: "suggested-alerts", text: "Suggested alerts", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="operations/observability"
        title="Observability"
        description="Traces, metrics, structured logs, redaction guarantees and rendered dashboard examples with PromQL."
        :headings="headings"
    >
        <p>Trivium emits OpenTelemetry-compatible traces, metrics and structured logs through <code>System.Diagnostics</code> and <code>Microsoft.Extensions.Logging</code>. The framework records names, identifiers and bounded classifications only.</p>
        <h2 id="register-instrumentation">Register instrumentation</h2>
        <Snippet file="HostingSnippet.cs" region="telemetry" title="HostingSnippet.cs" filename="WithTriviumInstrumentation" />
        <p><code>WithTriviumInstrumentation()</code> adds <code>ActivitySource "Trivium"</code> and <code>Meter "Trivium"</code> to your OpenTelemetry pipeline. Exporters, sampling and resource attributes stay your host's choice. Core packages depend only on <code>System.Diagnostics</code>; <code>Trivium.OpenTelemetry</code> wires the OpenTelemetry SDK.</p>
        <h2 id="one-update-one-trace">One update, one trace</h2>
        <p>One update produces one <code>trivium.update.dispatch</code> activity. Webhook request spans parent the dispatch when present; deduplication, handler and Telegram client spans are descendants sharing its trace id.</p>
        <TraceWaterfall />
        <p>Each framework activity records a fixed set of bounded tags. The marker colours match the spans in the trace above.</p>
        <ActivityReference />
        <p><code>trivium.route</code> and <code>trivium.handler</code> are omitted when no route matched. <code>trivium.outcome</code> is one of <code>Dispatched</code>, <code>Acknowledged</code>, <code>Deferred</code>, <code>Failed</code>, <code>Cancelled</code> or <code>Error</code>. For <code>AfterEnqueue</code>, the queued update carries the webhook activity context and resumes the trace in the background dispatcher.</p>
        <p>Filter trace panels by <code>trivium.update_id</code> to follow one update across the transport, route, handler and Telegram calls. Update ids stay in traces and logs, never in metric labels, so high-cardinality filtering is safe.</p>
        <h3 id="application-spans">Application spans</h3>
        <p>Trivium does not instrument your data access. Create your own <code>ActivitySource</code> and <code>Meter</code>, register them with the OpenTelemetry pipeline, and start activities inside handlers; they parent under <code>trivium.handler.invocation</code> through <code>Activity.Current</code>. Keep operation names bounded and never use chat ids, user ids or SQL text as metric labels.</p>
        <h2 id="metrics">Metrics</h2>
        <p>The meter is <code>Trivium</code>. Labels are bounded: no chat id, user id, message id, text, callback data or URL is ever a label.</p>
        <MetricsReference />
        <p>Deduplication hits count <code>duplicate</code> results; misses count <code>accepted</code> results. <code>in_progress</code> and <code>error</code> appear only in <code>trivium.deduplication.duration</code>.</p>
        <h2 id="dashboard-examples">Dashboard examples</h2>
        <p>The panels below visualize the documented metrics with <strong>illustrative sample data</strong> — they show the shape of a healthy dashboard and the exact PromQL next to each chart, not a recording from a live deployment.</p>
        <ObservabilityDashboard />
        <h2 id="logs">Logs</h2>
        <p>Trivium uses source-generated <code>LoggerMessage</code> methods and structured scopes with the keys <code>BotId</code>, <code>BotName</code>, <code>UpdateId</code>, <code>UpdateKind</code> and <code>Route</code>. Log events never include message text, captions, callback payloads, file URLs, phone numbers, tokens or secrets. There is no framework debug logging of payload content; if your application adds debug logging, it must explicitly opt in and redact personal data itself.</p>
        <h2 id="suggested-alerts">Suggested alerts</h2>
        <ul>
            <li>Failure ratio by update kind stays below your threshold for five minutes.</li>
            <li>p95 dispatch or handler latency grows beyond your service objective.</li>
            <li>Telegram client <code>429</code> or <code>5xx</code> status share rises sharply.</li>
            <li>Polling health is degraded or unhealthy, or a polling circuit breaker opens.</li>
            <li>Webhook queue depth (<code>AfterEnqueue</code>) approaches <code>QueueCapacity</code>, or webhook health reports delivery errors.</li>
            <li>Deduplication hit ratio spikes, which can indicate retry storms or duplicate delivery.</li>
        </ul>
    </DocPage>
</template>
