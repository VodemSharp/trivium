<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "pattern", text: "Pattern", depth: 2 },
    { id: "keep-paths-short-and-versioned", text: "Keep paths short and versioned", depth: 2 },
    { id: "testing-pagination", text: "Testing pagination", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="cookbook/pagination"
        title="Pagination"
        description="Page through a list with inline navigation and safe callback data."
        :headings="headings"
    >
        <p>Pagination combines three ideas: a bounded page number in callback data, a deterministic list slice and editing the message in place so the chat does not fill with stale menus.</p>
        <h2 id="pattern">Pattern</h2>
        <Snippet file="PaginationSnippet.cs" title="PaginationSnippet.cs" filename="bounded pages + inline navigation" />
        <p>Key details:</p>
        <ul>
            <li><strong>Clamp the page number.</strong> <code>int.TryParse</code> with <code>CultureInfo.InvariantCulture</code> plus <code>Math.Clamp</code> means stale or forged callback data can only select a valid page.</li>
            <li><strong>Compute the keyboard from data.</strong> Previous and Next buttons appear only when they lead somewhere; callback data stays short (<code>page:2</code>), well under the 64-byte limit.</li>
            <li><strong>Start with a message, then edit it.</strong> <code>/items</code> sends the first page. The callback handler edits the message with <code>BotClient.EditMessageText(chatId, messageId, text, replyMarkup: keyboard, cancellationToken: ct)</code> and then answers the callback query. The callback query carries the message to edit; guard against <code>query.Message is not Message</code> for inaccessible messages.</li>
            <li><strong>Do not store pagination state.</strong> The page number is in the callback data; the items come from your data source or a deterministic query. If the list can change, accept that a page boundary may shift between presses.</li>
        </ul>
        <Callout type="tip" title="Large lists">
        <p>For large or dynamic lists, encode a cursor or item id instead of a page number and query the next slice from your store. Trivium routing is the same; only the callback payload and query change.</p>
        </Callout>
        <h2 id="keep-paths-short-and-versioned">Keep paths short and versioned</h2>
        <p>Use compact colon-separated paths such as <code>page:{number}</code> and validate captured values in the handler. When the payload shape changes, add a version segment such as <code>v1:page:{number}</code> and keep both templates while old keyboards may still be tapped. Telegram limits callback data to 64 bytes; Trivium adds no payload codec or JSON format.</p>
        <h2 id="testing-pagination">Testing pagination</h2>
        <p>Dispatch <code>UpdateBuilder.CreateCallbackQuery("page:2")</code> into a test host, enqueue both a <code>Message</code> for the edit and <code>true</code> for <code>AnswerCallbackQuery</code>, then assert the <code>EditMessageTextRequest</code> text and inline keyboard contain the expected page. Also test <code>page:999</code> and <code>page:abc</code> to prove the clamping and fallback logic.</p>
    </DocPage>
</template>
