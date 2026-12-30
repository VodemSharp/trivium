<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "templates", text: "Templates", depth: 2 },
    { id: "precedence", text: "Precedence", depth: 2 },
    { id: "parameters-and-arguments", text: "Parameters and arguments", depth: 2 },
    { id: "guards-deny-stops-the-route", text: "Guards: deny stops the route", depth: 2 },
    { id: "middleware", text: "Middleware", depth: 2 },
    { id: "validation-at-build-and-startup", text: "Validation at build and startup", depth: 2 },
];

const code1 = String.raw`Route:   /move {direction} {steps}
Update:  /move@MyBot   north 3 now
Match:   template (mention normalized)
Params:  direction = north, steps = 3
Args:    "now"   (trimmed remainder)`;
</script>

<template>
    <DocPage
        slug="concepts/routing"
        title="Routing model"
        description="Templates, deterministic precedence, arguments, guards and middleware."
        :headings="headings"
    >
        <p>Trivium routes by <strong>update kind</strong> first, then by a small template language. The order is fixed so a route table has one predictable answer for every update.</p>
        <RoutingDiagram />
        <h2 id="templates">Templates</h2>
        <p>A template is a list of segments:</p>
        <ul>
            <li><strong>Message and inline templates</strong> split on whitespace. Empty segments are dropped.</li>
            <li><strong>Callback and widget query templates</strong> split on <code>:</code>. An empty segment is invalid.</li>
            <li>A segment is either <strong>literal text</strong> or a whole-segment <strong>capture</strong> like <code>{name}</code>. <code>item-{id}</code> is rejected; use <code>item {id}</code> for message commands or <code>item:{id}</code> for callbacks and widget queries.</li>
            <li>A template needs at least one literal segment, and capture names must be unique.</li>
            <li>Matching is ordinal and case-sensitive by default. Set <code>IgnoreCase = true</code> per route when you need it.</li>
            <li>Routing input is the update kind's text field: message text, inline query text, callback data or widget query data. Captions and other media fields are payload, not routing input.</li>
        </ul>
        <p>Examples that work:</p>
        <Snippet file="RoutingSnippet.cs" region="templates" />
        <h2 id="precedence">Precedence</h2>
        <ol>
            <li><strong>Update kind</strong> must match the route kind.</li>
            <li><strong>Exact template</strong> — every segment is literal and matches — wins over anything that captures or leaves arguments.</li>
            <li><strong>Most specific template</strong>: more literal segments, then more literal characters, then more segments. Two routes with equal specificity that can match the same text are rejected at build time and again at startup.</li>
            <li>A <strong>message template</strong> matches a prefix of the segments; the trimmed remainder becomes <code>CommandArguments</code>. A <strong>callback or widget query template</strong> must consume every segment.</li>
            <li>The kind's <strong>default route</strong> runs when no template matches.</li>
            <li>The table's <strong>fallback route</strong> catches anything else, including unknown update kinds when a catch-all is declared.</li>
            <li><strong>No match</strong>: the transport acknowledges the update without invoking a handler.</li>
        </ol>
        <p><code>/start@MyBot</code> is normalized to <code>/start</code> when the mention is this bot's username, case-insensitively. Any other mention matches nothing — including any mention when the bot has no configured username, because it cannot be verified. Matching is whole-segment: <code>/start</code> does not match <code>/startle</code>.</p>
        <h2 id="parameters-and-arguments">Parameters and arguments</h2>
        <CodeBlock lang="text" :code="code1" />
        <ul>
            <li><code>ctx.Parameters.TryGet("direction", out var direction)</code> reads captures by template name.</li>
            <li><code>ctx.Arguments</code> is a <code>CommandArguments</code> value: <code>Raw</code> is the trimmed tail, <code>Values</code> is a quote-aware token list, <code>TryGet&lt;T&gt;(index, out value)</code> parses an invariant-culture token, and <code>IsEmpty</code> reports an empty tail.</li>
            <li>Parsing never throws on malformed input: <code>TryGet</code> returns <code>false</code>, and an unbalanced quote runs to the end of the tail.</li>
            <li>On callback and widget query routes, parameters come from <code>ctx.Parameters</code>; the route text is the raw <code>data</code> string.</li>
        </ul>
        <Callout type="note" title="Route data is matched as raw strings">
        <p>Callback and widget query data are matched by colon-separated templates. Trivium adds no payload codec or version field; put a version segment in the template when paths evolve, such as <code>v1:menu:{section}</code>, and validate captured segments in the handler. Telegram limits both data strings to 64 bytes.</p>
        </Callout>
        <h2 id="guards-deny-stops-the-route">Guards: deny stops the route</h2>
        <p>A guard answers one question: may this route run? It returns <code>GuardResult.Allow</code> or <code>GuardResult.Deny(reason)</code>. Guard sources run in this order:</p>
        <ol>
            <li><strong>Global guards</strong> — <code>IUpdateGuard</code> services registered in DI, in registration order.</li>
            <li><strong>Route guard attributes</strong> — attributes that implement <code>IUpdateGuard</code>, collected from the handler class and method.</li>
        </ol>
        <p>Authorization is application code. Trivium ships the seam, not a role or permission model. A typical guard attribute reads your own options or data store from the update scope:</p>
        <Snippet file="GuardSnippet.cs" title="OwnerOnlyAttribute.cs" filename="guard + options + actor" />
        <p>Attach it to a controller to protect every route on that controller, or to a single handler:</p>
        <Snippet file="RoutingSnippet.cs" region="admin-controller" />
        <Callout type="warning" title="A denial never falls back">
        <p>A denied route does not run and does not fall through to a default route, fallback route or unfiltered list. The transport acknowledges the update so Telegram does not retry it.</p>
        </Callout>
        <h2 id="middleware">Middleware</h2>
        <p>Middleware wraps the handler and is registered as <code>IUpdateMiddleware</code> services in DI. Middleware runs in registration order after guards; <code>Trivium.Hosting</code> prepends its update log scope as the outermost stage. The example records a flag in <code>ctx.Items</code> before continuing the pipeline.</p>
        <Snippet file="RoutingSnippet.cs" region="middleware" />
        <p>Middleware can short-circuit by not calling <code>pipeline</code>. It receives the same context and cancellation token as the handler; use <code>ctx.Items</code> to pass values down the chain. Exceptions from middleware are reported to the error handler and return <code>DispatchResult.Failed</code>.</p>
        <h2 id="validation-at-build-and-startup">Validation at build and startup</h2>
        <ul>
            <li>Duplicate templates, templates that differ only in capture names, ambiguous equal-specificity routes, duplicate defaults and duplicate fallbacks fail at compile time (<code>TRIVIUM0001</code>–<code>TRIVIUM0003</code>).</li>
            <li>Invalid template syntax is <code>TRIVIUM0014</code>.</li>
            <li>A route scoped with <code>[Bot("name")]</code> is checked against configured bots at startup; an unknown bot name fails startup.</li>
            <li>The route table is immutable after creation.</li>
        </ul>
    </DocPage>
</template>
