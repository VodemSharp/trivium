<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "send-a-keyboard-and-route-raw-callback-paths", text: "Send a keyboard and route raw callback paths", depth: 2 },
    { id: "version-callback-paths-in-the-template", text: "Version callback paths in the template", depth: 2 },
    { id: "common-pitfalls", text: "Common pitfalls", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="cookbook/callbacks"
        title="Callback keyboards"
        description="Build inline keyboards and route callback data deterministically with colon-separated templates."
        :headings="headings"
    >
        <p>Inline keyboards are the main interactive surface in Telegram bots. Trivium routes callback queries by their raw <code>data</code> string and lets handlers update the message or answer the query through context helpers.</p>
        <h2 id="send-a-keyboard-and-route-raw-callback-paths">Send a keyboard and route raw callback paths</h2>
        <p>Callback templates split on <code>:</code>. A template like <code>v1:menu:{section}</code> captures the third segment and requires the whole string to be consumed.</p>
        <Snippet file="CallbacksSnippet.cs" title="CallbacksSnippet.cs" filename="versioned paths + default route" />
        <p>Walk through the example:</p>
        <ol>
            <li><code>/settings</code> sends a message through <code>ctx.BotClient</code> with an <code>InlineKeyboardMarkup</code>. Remember to answer the callback query and replace or remove the keyboard when it is no longer valid.</li>
            <li>Pressing <strong>Theme</strong> sends <code>v1:menu:theme</code>. The <code>[CallbackQuery("v1:menu:{section}")]</code> route matches, captures <code>section = "theme"</code> and calls <code>OpenSectionAsync</code>.</li>
            <li>The helper answers the callback query (Telegram requires an answer within a short window) and edits the message through <code>ctx.EditAsync</code>.</li>
            <li>The default <code>[CallbackQuery]</code> route catches stale or unknown button data and answers it.</li>
        </ol>
        <Callout type="warning" title="Always answer callback queries">
        <p>Telegram shows a progress spinner until the bot calls <code>AnswerCallbackQuery</code>. <code>ctx.AnswerCallbackAsync</code> and advanced <code>ITelegramBotClient</code> overloads are both fine; missing answers make the UI feel broken even when state changed.</p>
        </Callout>
        <h2 id="version-callback-paths-in-the-template">Version callback paths in the template</h2>
        <p>Callback data is a raw string matched by the template; Trivium ships no payload codec or JSON format. Put a version segment in the path when the shape evolves, for example <code>v1:menu:{section}</code>. Keep an older template route alongside the new one while old keyboards may still be tapped, then remove it when they are gone. Telegram limits callback data to 64 bytes; a fully literal template longer than 64 bytes produces <code>TRIVIUM0006</code>, while captured segments depend on the value sent at runtime.</p>
        <Callout type="security" title="Callback data is untrusted input">
        <p>Keep secrets and sensitive personal data out of callback payloads. Anyone can replay or edit callback data; validate captured segments and always re-check authorization and current state in the handler.</p>
        </Callout>
        <h2 id="common-pitfalls">Common pitfalls</h2>
        <ul>
            <li><strong>Duplicate default routes.</strong> Only one default <code>[CallbackQuery]</code> route is allowed per bot scope. Scope handlers with <code>[Bot("...")]</code> or use raw templates for navigation.</li>
            <li><strong>Unanswered callbacks.</strong> Answer before or after expensive work, but answer.</li>
            <li><strong>Stale buttons.</strong> A user can press an old button after state changed. Treat <code>page</code> or <code>id</code> values as requests and validate them before editing.</li>
            <li><strong>Editing a message with no target.</strong> <code>ctx.EditAsync</code> throws <code>InvalidOperationException</code> when the callback query has neither a message nor an <code>InlineMessageId</code>. Inline-message edits return <code>null</code> because Telegram does not return the edited message; use <code>ctx.BotClient</code> directly for custom inline-message edits.</li>
        </ul>
        <Callout type="tip" title="Test it">
        <p><code>UpdateBuilder.CreateCallbackQuery("v1:menu:theme")</code> builds a callback update; enqueue both a <code>Message</code> for the edit and <code>true</code> for <code>AnswerCallbackQuery</code>, then assert <code>FakeTelegramBotClient</code> captured the <code>AnswerCallbackQueryRequest</code> and <code>EditMessageTextRequest</code>. See <NuxtLink to="/cookbook/testing/">Testing</NuxtLink>.</p>
        </Callout>
    </DocPage>
</template>
