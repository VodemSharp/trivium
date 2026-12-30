<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "_1-a-transport-receives-the-update", text: "1. A transport receives the update", depth: 2 },
    { id: "_2-ingress-filters-run-before-routing", text: "2. Ingress filters run before routing", depth: 2 },
    { id: "_3-the-route-matcher-chooses-one-route", text: "3. The route matcher chooses one route", depth: 2 },
    { id: "_4-one-scope-then-guards-and-middleware", text: "4. One scope, then guards and middleware", depth: 2 },
    { id: "_5-the-generated-invoker-calls-the-handler-directly", text: "5. The generated invoker calls the handler directly", depth: 2 },
    { id: "_6-errors-are-classified-not-swallowed", text: "6. Errors are classified, not swallowed", depth: 2 },
    { id: "cancellation-and-timeouts", text: "Cancellation and timeouts", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="concepts/how-it-works"
        title="How it works"
        description="Follow one Telegram update through ingress filters, routing, scopes, guards, middleware and the generated handler call."
        :headings="headings"
    >
        <p>An update enters through polling, a webhook request or a test dispatch. From there the path is identical. This page walks the pipeline in order and explains which decisions belong to the framework and which belong to your application.</p>
        <PipelineDiagram />
        <h2 id="_1-a-transport-receives-the-update">1. A transport receives the update</h2>
        <ul>
            <li><strong>Polling</strong> runs one restartable background worker per bot. It sends the generated allowed-update set to <code>GetUpdates</code> and dispatches updates sequentially, so nothing buffers without bound.</li>
            <li><strong>Webhooks</strong> accept <code>POST /trivium/bots/{botId}/updates</code>. The endpoint validates the secret, content type, body size and JSON depth before it hands the update to the dispatcher.</li>
            <li><strong>In-process dispatch</strong> uses the same keyed dispatcher through <code>Trivium.Testing</code> or your own hosted worker.</li>
        </ul>
        <p>Transports hand over the bot id and the raw update and own no routing or deduplication policy. For <code>AckMode.AfterEnqueue</code>, the webhook endpoint runs the ingress seam before enqueueing; inline dispatch runs it inside the dispatcher.</p>
        <h2 id="_2-ingress-filters-run-before-routing">2. Ingress filters run before routing</h2>
        <p>For inline dispatch, the dispatcher calls the ingress pipeline. Filters receive the bot id, the raw update and the cancellation token. The first result other than <code>Continue</code> stops the update:</p>
        <ul>
            <li><code>Acknowledge</code> returns <code>DispatchResult.Acknowledged</code> (webhook <code>200</code>, polling advances).</li>
            <li><code>Defer</code> returns <code>DispatchResult.Deferred</code> (webhook <code>409</code>, polling holds its offset).</li>
        </ul>
        <p>The dispatcher also calls optional <code>CompleteAsync</code> and <code>AbandonAsync</code> hooks on the filter contract. A successful dispatch — including no matching route or a guard denial — completes the claim. A failure or cancellation abandons it. This is what lets deduplication release a lease after a failed handler so Telegram's retry can be processed.</p>
        <h2 id="_3-the-route-matcher-chooses-one-route">3. The route matcher chooses one route</h2>
        <p>The update kind and its routing text are matched in a fixed order:</p>
        <ol>
            <li>exact template;</li>
            <li>most specific template;</li>
            <li>default route for the update kind;</li>
            <li>fallback catch-all.</li>
        </ol>
        <p>If nothing matches, the update is acknowledged without creating a scope or calling a handler. The matching rules and template syntax are covered in <NuxtLink to="/concepts/routing/">Routing model</NuxtLink>.</p>
        <h2 id="_4-one-scope-then-guards-and-middleware">4. One scope, then guards and middleware</h2>
        <p>After a match, the dispatcher creates an async DI scope and a <code>TriviumContext</code>. The context exposes:</p>
        <ul>
            <li><code>Envelope</code> — bot id, update id, kind, actor, chat, source, received time and optional raw JSON;</li>
            <li><code>BotClient</code> — the keyed <code>ITelegramBotClient</code> for this bot;</li>
            <li><code>Services</code> — the update-scoped <code>IServiceProvider</code>;</li>
            <li><code>Match</code> — the route, parameters, arguments and match quality;</li>
            <li><code>BotInfo</code> — the bot's name, id and username;</li>
            <li><code>Items</code> — a bag for coordinating middleware and handlers.</li>
        </ul>
        <p>Global guards run first, then route guard attributes. A guard returns <code>Allow</code> or <code>Deny</code>; a denial stops the update immediately. It does not fall through to a default or fallback route. Middleware wraps the handler after guards, so a denial cannot be bypassed by middleware ordering.</p>
        <h2 id="_5-the-generated-invoker-calls-the-handler-directly">5. The generated invoker calls the handler directly</h2>
        <p>The generator emits a switch over route ids that calls each handler method directly. Instance controllers are resolved from the update scope; static handlers are called as method groups. Captured route segments are available on <code>ctx.Parameters</code>; the typed update payload stays available unchanged.</p>
        <h2 id="_6-errors-are-classified-not-swallowed">6. Errors are classified, not swallowed</h2>
        <ul>
            <li><code>OperationCanceledException</code> is cancellation, not an error; telemetry records <code>Cancelled</code>.</li>
            <li>Telegram <code>ApiRequestException</code> propagates to your error handler with status and description intact.</li>
            <li>Guard, middleware and handler exceptions go to <code>IUpdateErrorHandler</code>. <code>Trivium.Hosting</code> registers <code>LoggingUpdateErrorHandler</code> by default; registering your own handler before startup replaces it.</li>
            <li>Failures in an ingress filter, envelope creation or the matcher happen before there is an update context, so they escape to the transport.</li>
        </ul>
        <h2 id="cancellation-and-timeouts">Cancellation and timeouts</h2>
        <p>The handler's token carries host shutdown and, for webhooks, the configured <code>HandlerTimeout</code>. It does <strong>not</strong> carry the HTTP request abort token: a dropped client connection must not cancel work whose reply goes out through <code>ITelegramBotClient</code>. The request abort token only covers reading the request body.</p>
        <Callout type="note" title="At-least-once by default">
        <p>Telegram delivers updates at least once. Polling advances its offset after an update is processed; Telegram retries every non-2xx webhook response until it gives up, and only a 2xx response acknowledges the update. Handlers should be idempotent, or you can add the optional deduplication ingress filter.</p>
        </Callout>
    </DocPage>
</template>
