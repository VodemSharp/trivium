<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "dispatch-through-a-small-route-table", text: "Dispatch through a small route table", depth: 2 },
    { id: "build-updates-with-updatebuilder", text: "Build updates with UpdateBuilder", depth: 2 },
    { id: "test-the-generated-application-too", text: "Test the generated application too", depth: 2 },
    { id: "testing-guards-middleware-and-ingress", text: "Testing guards, middleware and ingress", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="cookbook/testing"
        title="Testing"
        description="Write fast, deterministic handler tests with Trivium.Testing."
        :headings="headings"
    >
        <p><code>Trivium.Testing</code> gives you three primitives: <code>UpdateBuilder</code> to create Telegram updates, <code>FakeTelegramBotClient</code> to capture outbound requests and <code>TriviumTestHost</code> to dispatch through the real routing and middleware pipeline without a network or a generated project.</p>
        <h2 id="dispatch-through-a-small-route-table">Dispatch through a small route table</h2>
        <Snippet file="StartCommandTests.cs" title="StartCommandTests.cs" filename="xunit test with TriviumTestHost" />
        <p>What the test proves:</p>
        <ul>
            <li>the <code>MessageRoute</code> matches <code>/start</code>;</li>
            <li>the handler runs in a scope and calls the client;</li>
            <li>the <code>SendMessageRequest</code> carries the expected text and chat id;</li>
            <li>the dispatch result is <code>DispatchResult.Dispatched</code>.</li>
        </ul>
        <p><code>TriviumTestHostBuilder</code> supports the full pipeline when a test needs it:</p>
        <ul>
            <li><code>.ConfigureServices(...)</code> registers scoped services and controllers;</li>
            <li><code>.AddHandler(route, ...)</code> binds handlers to table routes;</li>
            <li><code>.UseGuards(...)</code>, <code>.UseMiddleware(...)</code>, <code>.UseIngress(...)</code>, <code>.UseErrorHandler(...)</code>;</li>
            <li><code>.WithBotId(...)</code>, <code>.WithBotName(...)</code>, <code>.WithBotUsername(...)</code>, <code>.WithTimeProvider(...)</code>.</li>
        </ul>
        <h2 id="build-updates-with-updatebuilder">Build updates with UpdateBuilder</h2>
        <p><code>UpdateBuilder</code> has a factory for every update kind, with realistic optional fields and configurable chat, user, message and update ids:</p>
        <Snippet file="TestingExamplesSnippet.cs" region="builders" />
        <p>Use <code>FakeTelegramBotClient.Enqueue(response)</code> to supply return values a handler expects, then assert on <code>host.Client.Requests</code> for <code>SendMessageRequest</code>, <code>EditMessageTextRequest</code>, <code>AnswerCallbackQueryRequest</code> and other Telegram.Bot request types.</p>
        <h2 id="test-the-generated-application-too">Test the generated application too</h2>
        <p>Unit tests with a hand-written route table are fast, but they do not exercise the source generator. For generated routes:</p>
        <ul>
            <li>the repository's generator test project compiles attribute-first controllers and asserts snapshots, diagnostics, invokers, command manifests and route emission;</li>
            <li>sample tests dispatch through generated <code>TriviumApplication</code> routes with fake clients and <code>WebApplicationFactory</code> for webhook hosts.</li>
        </ul>
        <Callout type="tip" title="Keep time deterministic">
        <p>Inject <code>TimeProvider</code>. When a handler depends on time, pass a <code>FakeTimeProvider</code> from <code>Microsoft.Extensions.TimeProvider.Testing</code> through the test host or DI instead of sleeping or using wall-clock time. Injecting the clock keeps time-dependent handlers deterministic and independent of wall-clock time.</p>
        </Callout>
        <h2 id="testing-guards-middleware-and-ingress">Testing guards, middleware and ingress</h2>
        <ul>
            <li><strong>Guards:</strong> add a denying guard and assert the handler never ran and the result is still <code>Dispatched</code> (a denied route is acknowledged).</li>
            <li><strong>Middleware:</strong> assert invocation order and that a short-circuiting middleware stops the handler.</li>
            <li><strong>Ingress filters:</strong> pass an <code>UpdateIngress</code> with a test <code>IUpdateIngressFilter</code> to <code>UseIngress(...)</code>, or exercise <code>AddDeduplication()</code> against a generated host, and assert <code>Acknowledged</code> / <code>Deferred</code> / <code>Dispatched</code> results; contract tests for <code>IUpdateDeduplicator</code> use the in-memory implementation as the reference.</li>
            <li><strong>Errors:</strong> use a custom <code>IUpdateErrorHandler</code> to capture escaped exceptions and assert <code>DispatchResult.Failed</code>.</li>
        </ul>
    </DocPage>
</template>
