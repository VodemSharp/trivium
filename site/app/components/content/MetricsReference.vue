<script setup lang="ts">
interface Metric {
    name: string;
    type: string;
    unit: string;
    labels: string[];
}

const metrics: Metric[] = [
    {
        name: "trivium.update.received.count",
        type: "Counter",
        unit: "{update}",
        labels: ["trivium.bot_id", "trivium.update_kind", "trivium.transport"],
    },
    {
        name: "trivium.update.processed.count",
        type: "Counter",
        unit: "{update}",
        labels: ["trivium.bot_id", "trivium.update_kind", "trivium.transport", "trivium.outcome"],
    },
    {
        name: "trivium.update.failed.count",
        type: "Counter",
        unit: "{update}",
        labels: ["trivium.bot_id", "trivium.update_kind", "trivium.transport", "trivium.outcome"],
    },
    {
        name: "trivium.update.duration",
        type: "Histogram",
        unit: "s",
        labels: ["trivium.bot_id", "trivium.update_kind", "trivium.transport", "trivium.outcome"],
    },
    {
        name: "trivium.handler.duration",
        type: "Histogram",
        unit: "s",
        labels: ["trivium.bot_id", "trivium.update_kind", "trivium.route"],
    },
    {
        name: "trivium.client.request.count",
        type: "Counter",
        unit: "{request}",
        labels: ["trivium.bot_id", "trivium.bot_name", "trivium.client.method", "trivium.status"],
    },
    {
        name: "trivium.client.request.duration",
        type: "Histogram",
        unit: "s",
        labels: ["trivium.bot_id", "trivium.bot_name", "trivium.client.method", "trivium.status"],
    },
    {
        name: "trivium.deduplication.hit.count",
        type: "Counter",
        unit: "{update}",
        labels: ["trivium.bot_id", "trivium.deduplication.result"],
    },
    {
        name: "trivium.deduplication.miss.count",
        type: "Counter",
        unit: "{update}",
        labels: ["trivium.bot_id", "trivium.deduplication.result"],
    },
    {
        name: "trivium.deduplication.duration",
        type: "Histogram",
        unit: "s",
        labels: ["trivium.bot_id", "trivium.deduplication.result"],
    },
    {
        name: "trivium.webhook.queue.depth",
        type: "UpDownCounter",
        unit: "{update}",
        labels: ["trivium.bot_name"],
    },
];
</script>

<template>
    <table class="metric-table">
        <thead>
            <tr>
                <th>Metric</th>
                <th>Labels</th>
            </tr>
        </thead>
        <tbody>
            <tr v-for="metric in metrics" :key="metric.name">
                <td>
                    <div class="metric-summary">
                        <code class="metric-name">{{ metric.name }}</code>
                        <div class="metric-meta">
                            <span class="metric-type">{{ metric.type }}</span>
                            <code class="metric-unit">{{ metric.unit }}</code>
                        </div>
                    </div>
                </td>
                <td>
                    <div class="metric-labels" role="group" aria-label="Labels">
                        <code v-for="label in metric.labels" :key="label" class="metric-label">{{ label }}</code>
                    </div>
                </td>
            </tr>
        </tbody>
    </table>
</template>

<style scoped>
.metric-summary {
    display: flex;
    flex-direction: column;
    gap: 7px;
    min-width: 0;
}

.prose .metric-table {
    display: table;
    width: 100%;
    table-layout: fixed;
    border-collapse: collapse;
    overflow: visible;
}

.prose .metric-table th,
.prose .metric-table td {
    padding: 11px 13px;
    border: 1px solid var(--border);
    text-align: left;
    vertical-align: top;
}

.prose .metric-table th:first-child,
.prose .metric-table td:first-child {
    width: 42%;
}

.metric-table .metric-name {
    padding: 0;
    border: 0;
    background: transparent;
    color: var(--text);
    font-family: var(--font-mono);
    font-size: 0.8rem;
    font-weight: 700;
    overflow-wrap: anywhere;
}

.metric-meta {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    gap: 6px 8px;
}

.metric-type {
    padding: 2px 6px;
    border: 1px solid var(--border);
    border-radius: 4px;
    background: var(--bg-subtle);
    color: var(--text-muted);
    font-family: var(--font-mono);
    font-size: 0.62rem;
    font-weight: 700;
    letter-spacing: 0.06em;
    line-height: 1.4;
    text-transform: uppercase;
    white-space: nowrap;
}

.metric-labels {
    display: flex;
    flex-wrap: wrap;
    gap: 6px;
    align-content: flex-start;
    min-width: 0;
}

.metric-table .metric-label {
    padding: 2px 6px;
    border: 1px solid var(--border);
    border-radius: 4px;
    background: var(--bg-code);
    color: var(--text-muted);
    font-family: var(--font-mono);
    font-size: 0.68rem;
    line-height: 1.5;
    white-space: normal;
    overflow-wrap: anywhere;
}

.metric-table .metric-unit {
    padding: 2px 6px;
    border: 1px solid var(--border);
    border-radius: 4px;
    background: var(--bg-code);
    color: var(--text-muted);
    font-family: var(--font-mono);
    font-size: 0.68rem;
    line-height: 1.5;
    white-space: nowrap;
}

@media (max-width: 720px) {
    .prose .metric-table th:first-child,
    .prose .metric-table td:first-child {
        width: 46%;
    }
}
</style>
