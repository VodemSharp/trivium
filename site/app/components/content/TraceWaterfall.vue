<script setup lang="ts">
interface Span {
    name: string;
    detail: string;
    start: number;
    duration: number;
    color: string;
    indent: number;
}

const spans: Span[] = [
    {
        name: "trivium.webhook.request",
        detail: "Server · webhook endpoint",
        start: 0,
        duration: 164,
        color: "var(--chart-1)",
        indent: 0,
    },
    {
        name: "trivium.deduplication.claim",
        detail: "Internal · accepted",
        start: 4,
        duration: 8,
        color: "var(--chart-2)",
        indent: 0,
    },
    {
        name: "trivium.update.dispatch",
        detail: "Internal · Dispatched",
        start: 14,
        duration: 148,
        color: "var(--chart-1)",
        indent: 0,
    },
    {
        name: "trivium.handler.invocation",
        detail: 'route "/echo" · matched',
        start: 24,
        duration: 130,
        color: "var(--chart-5)",
        indent: 1,
    },
    {
        name: "trivium.client.request",
        detail: "Client · sendMessage · ok",
        start: 58,
        duration: 72,
        color: "var(--chart-3)",
        indent: 2,
    },
    {
        name: "application order lookup",
        detail: "child activity inside handler",
        start: 30,
        duration: 18,
        color: "var(--chart-4)",
        indent: 2,
    },
];

const width = 860;
const trackStart = 330;
const trackWidth = 490;
const rowHeight = 36;
const top = 68;
const height = top + spans.length * rowHeight + 30;
const aspectRatio = width / height;
const maxMs = 180;
const ticks = [0, 45, 90, 135, 180];

function x(value: number): number {
    return trackStart + (value / maxMs) * trackWidth;
}

function barWidth(duration: number): number {
    return Math.max(4, (duration / maxMs) * trackWidth);
}
</script>

<template>
    <DiagramFrame label="Trace waterfall for one webhook update" :aspect-ratio="aspectRatio">
        <svg :viewBox="`0 0 ${width} ${height}`" role="img" aria-labelledby="trace-title trace-desc">
            <title id="trace-title">Trace waterfall for one webhook update</title>
            <desc id="trace-desc">
                Example trace showing a 164 millisecond webhook request containing deduplication, dispatch, a handler
                invocation and a Telegram sendMessage call, with an application child span.
            </desc>

            <text x="20" y="22" class="diagram-text">One update, one trace — illustrative timings in milliseconds</text>

            <template v-for="tick in ticks" :key="tick">
                <path
                    :d="`M${x(tick)} ${top - 12} V${top + spans.length * rowHeight + 4}`"
                    class="chart-grid"
                ></path>
                <text :x="x(tick)" :y="top - 20" text-anchor="middle" class="chart-axis">{{ tick }} ms</text>
            </template>

            <template v-for="(span, index) in spans" :key="span.name">
                <text :x="20 + span.indent * 14" :y="top + index * rowHeight + 12" class="diagram-text">
                    {{ span.name }}
                </text>
                <text :x="20 + span.indent * 14" :y="top + index * rowHeight + 26" class="diagram-subtext">
                    {{ span.detail }}
                </text>
                <rect
                    :x="x(span.start)"
                    :y="top + index * rowHeight + 2"
                    :width="barWidth(span.duration)"
                    height="22"
                    rx="5"
                    :fill="span.color"
                    opacity="0.86"
                ></rect>
                <text :x="x(span.start) + barWidth(span.duration) + 7" :y="top + index * rowHeight + 17" class="chart-axis">
                    {{ span.duration }} ms
                </text>
            </template>
        </svg>
        <template #caption>
            Filter by <code>trivium.update_id</code> in traces to follow one update across transports, routing, handlers
            and Telegram calls.
        </template>
    </DiagramFrame>
</template>
