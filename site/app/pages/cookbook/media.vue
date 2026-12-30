<script setup lang="ts">
import type { DocHeading } from "~/types/docs";

const headings: DocHeading[] = [
    { id: "sending-and-receiving", text: "Sending and receiving", depth: 2 },
    { id: "what-to-remember", text: "What to remember", depth: 2 },
    { id: "media-groups", text: "Media groups", depth: 2 },
];
</script>

<template>
    <DocPage
        slug="cookbook/media"
        title="Media"
        description="Send photos, inspect incoming media and download files with bounded limits and cancellation."
        :headings="headings"
    >
        <p>Telegram media is handled through typed <code>Message</code> payloads and <code>ITelegramBotClient</code>. Trivium adds convenience helpers for bounded file downloads and live photos; everything else uses Telegram.Bot's normal API.</p>
        <h2 id="sending-and-receiving">Sending and receiving</h2>
        <Snippet file="MediaSnippet.cs" title="MediaSnippet.cs" filename="send, inspect and download" />
        <h2 id="what-to-remember">What to remember</h2>
        <ul>
            <li><strong>Sending</strong> uses <code>ctx.BotClient.SendPhoto</code> or any other Bot API method. Build an <code>InputFile</code> from a file id, URL or stream. <code>ITelegramBotClient</code> keeps every advanced option available.</li>
            <li><strong>Receiving</strong> is payload inspection: <code>Message.Photo</code> is a size array (the last entry is the largest), <code>Message.Document</code> carries file metadata, and <code>Message.MediaGroupId</code> groups album items. For an ordinary message update the update kind is <code>Message</code>; edited messages, channel posts, business messages and guest messages have different update kinds, so check both kind and payload.</li>
            <li><strong>Downloading</strong> should go through <code>ctx.DownloadFileAsync</code>. The <code>FileBase</code> overload checks the declared size, the size reported by <code>GetFile</code>, and the bytes actually written to your stream, and propagates cancellation; the string-id overload skips the declared-size check. The destination stream stays yours.</li>
            <li><strong>Uploads and large files</strong> belong in application code with your own storage, virus scanning and size policy. Telegram's bot download limit is enforced by the Bot API; design for failure and avoid buffering unbounded data in memory.</li>
        </ul>
        <Callout type="security" title="Treat file URLs and metadata as sensitive">
        <p>File URLs, captions and document names can contain personal data. Trivium does not log them by default; if you add application logging, redact them yourself. Do not trust <code>FileName</code> for paths on disk.</p>
        </Callout>
        <h2 id="media-groups">Media groups</h2>
        <p>An album arrives as several separate <code>Message</code> updates with the same <code>MediaGroupId</code>, and no guarantee of delivery order. Collect items by <code>MediaGroupId</code> in application storage and process the group when complete or after a short debounce; do not post a separate reply to every item.</p>
    </DocPage>
</template>
