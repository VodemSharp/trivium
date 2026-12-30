<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "define-scoped-controllers", text: "Define scoped controllers", depth: 2 },
    { id: "register-the-bots", text: "Register the bots", depth: 2 },
    { id: "isolation-rules", text: "Isolation rules", depth: 2 },
    { id: "command-sync-per-bot", text: "Command sync per bot", depth: 2 },
    { id: "testing-a-multi-bot-host", text: "Testing a multi-bot host", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="cookbook/multi-bot"
        title="Multi-bot hosts"
        description="Run several bots in one process with isolated routes, command manifests, transports and data partitions."
        :headings="headings"
    >
        <p>A multi-bot host is one <code>AddTrivium&lt;TriviumApplication&gt;</code> registration with several named bots. Each bot gets its own keyed client, dispatcher, options, command manifest and health entry.</p>
        <h2 id="define-scoped-controllers">Define scoped controllers</h2>
        <Snippet file="MultiBotSnippet.cs" title="MultiBotSnippet.cs" filename="per-bot routes + shared route" />
        <ul>
            <li><code>[Bot("support")]</code> and <code>[Bot("shop")]</code> scope a class or method to one bot name. Both bots can declare <code>/start</code> without a route conflict because their scopes do not overlap.</li>
            <li>A controller without <code>[Bot]</code> serves every bot. The shared <code>/help</code> route reads <code>ctx.BotInfo</code> to reply with the right identity.</li>
            <li>A method-level <code>[Bot]</code> overrides the class-level scope. A route scoped to an unconfigured bot fails startup.</li>
            <li>Configure each bot with its own transport: one can poll while another uses webhooks. Remember to call <code>AddTriviumWebhook()</code> and <code>MapTriviumWebhook()</code> when any bot uses the webhook transport.</li>
        </ul>
        <h2 id="register-the-bots">Register the bots</h2>
        <Snippet file="MultiBotExamplesSnippet.cs" region="registration" />
        <p><code>AddBot</code> rejects empty or duplicate names immediately. Startup validation checks tokens, transport, route scopes, that every route has a handler, and webhook options before any transport starts.</p>
        <h2 id="isolation-rules">Isolation rules</h2>
        <table>
            <thead>
                <tr>
                    <th>Concern</th>
                    <th>How it is isolated</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td>Clients</td>
                    <td>Keyed <code>ITelegramBotClient</code> per bot; <code>ctx.BotClient</code> is the current bot's client</td>
                </tr>
                <tr>
                    <td>Dispatch</td>
                    <td>Keyed <code>IUpdateDispatcher</code> per bot; <code>TriviumContext.BotInfo</code> names the current bot</td>
                </tr>
                <tr>
                    <td>Routes</td>
                    <td><code>[Bot]</code> scopes; unscoped routes run for every bot</td>
                </tr>
                <tr>
                    <td>Commands</td>
                    <td>Generated per-bot manifests; <code>WithCommandSync</code> runs per bot</td>
                </tr>
                <tr>
                    <td>Data</td>
                    <td>Application-owned <code>bot_id</code> column; <code>IBotContextAccessor</code> is set before guards run</td>
                </tr>
                <tr>
                    <td>Lifecycle</td>
                    <td><code>IBotLifecycle</code> restarts one polling bot without stopping the host</td>
                </tr>
            </tbody>
        </table>
        <Callout type="security" title="Never read across bots">
        <p>Every application query must include the current <code>BotId</code>. Do not rely on handler discipline alone: enforce it in your repository methods and test that one bot cannot load another bot's state.</p>
        </Callout>
        <h2 id="command-sync-per-bot">Command sync per bot</h2>
        <p>Each bot advertises only the commands that apply to it plus shared commands. <code>MissingOnly</code> appends missing commands and never deletes manually managed ones; <code>Replace</code> sets the exact manifest for that bot only. A sync failure for one bot logs a warning and does not stop the other bots.</p>
        <h2 id="testing-a-multi-bot-host">Testing a multi-bot host</h2>
        <p>Sample tests drive both bots through their generated routes, keyed clients and command manifests with <code>FakeTelegramBotClient</code> without network calls. The repository's multi-bot sample demonstrates two polling bots with a shared <code>/help</code> route and per-bot <code>/start</code> handlers.</p>
    </DocPage>
</template>
