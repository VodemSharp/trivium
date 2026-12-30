<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "route-business-updates", text: "Route business updates", depth: 2 },
    { id: "partitioning-business-data", text: "Partitioning business data", depth: 2 },
    { id: "testing-business-updates", text: "Testing business updates", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="cookbook/business-bots"
        title="Business bots"
        description="Route business connections, business messages, edits and deletions, guest messages and join requests."
        :headings="headings"
    >
        <p>Telegram business accounts deliver updates through dedicated update kinds. Trivium maps each one to a route attribute and a typed payload, so business workflows sit next to regular bot routes without a separate framework.</p>
        <h2 id="route-business-updates">Route business updates</h2>
        <Snippet file="BusinessBotsSnippet.cs" title="BusinessBotsSnippet.cs" filename="connections, messages, guests and joins" />
        <p>The important kinds:</p>
        <table>
            <thead>
                <tr>
                    <th>Update kind</th>
                    <th>Attribute</th>
                    <th>Payload</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td>Business connection</td>
                    <td><code>[BusinessConnection]</code></td>
                    <td><code>BusinessConnection</code></td>
                </tr>
                <tr>
                    <td>Business inbox message</td>
                    <td><code>[BusinessMessage]</code></td>
                    <td><code>Message</code></td>
                </tr>
                <tr>
                    <td>Edited business message</td>
                    <td><code>[EditedBusinessMessage]</code></td>
                    <td><code>Message</code></td>
                </tr>
                <tr>
                    <td>Deleted business messages</td>
                    <td><code>[DeletedBusinessMessages]</code></td>
                    <td><code>BusinessMessagesDeleted</code></td>
                </tr>
                <tr>
                    <td>Guest message query</td>
                    <td><code>[GuestMessage]</code></td>
                    <td><code>Message</code></td>
                </tr>
                <tr>
                    <td>Chat join request</td>
                    <td><code>[ChatJoinRequest]</code></td>
                    <td><code>ChatJoinRequest</code></td>
                </tr>
            </tbody>
        </table>
        <ul>
            <li>Business messages carry the <code>BusinessConnectionId</code> on the <code>Message</code>; pass it to Bot API methods such as <code>ReadBusinessMessage</code> or <code>DeleteBusinessMessages</code>.</li>
            <li><code>[BusinessMessage("/catalog")]</code> behaves like <code>[MessageCommand("/catalog")]</code>: exact and templated business commands route with the same template rules.</li>
            <li>A business connection update may carry no chat, so do not call chat helpers blindly; store connection state in your application service instead.</li>
            <li><code>[GuestMessage]</code> handlers answer through <code>ctx.AnswerGuestAsync(result, ct)</code>; <code>[ChatJoinRequest]</code> handlers can approve or decline with <code>ctx.AnswerChatJoinRequestAsync(...)</code>.</li>
        </ul>
        <Callout type="note" title="Advanced business methods stay on the client">
        <p>Trivium provides routing, typed payloads and a small set of helpers. For gifts, Stories, checklists, business profile updates and account balances, call the corresponding methods on <code>ITelegramBotClient</code> — every Bot API method remains available.</p>
        </Callout>
        <h2 id="partitioning-business-data">Partitioning business data</h2>
        <p>One bot can be connected to several business accounts. Store records keyed by <code>BotId</code> and <code>BusinessConnectionId</code>, and scope every query to both. Treat the connection id and customer identifiers as sensitive data: keep them out of logs and metric labels, and define retention for cached business content.</p>
        <h2 id="testing-business-updates">Testing business updates</h2>
        <p><code>UpdateBuilder</code> includes factories for business connection, business message, edited/deleted business updates, guest messages, chat join requests and paid media. Test the routing matrix and assert the Bot API requests captured by <code>FakeTelegramBotClient</code>; the repository's business sample tests do this end to end through <code>WebApplicationFactory</code>.</p>
    </DocPage>
</template>
