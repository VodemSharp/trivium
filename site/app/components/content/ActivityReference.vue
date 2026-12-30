<script setup lang="ts">
interface Activity {
    name: string;
    kind: string;
    emitter: string;
    color: string;
    tags: string[];
}

const activities: Activity[] = [
    {
        name: "trivium.webhook.request",
        kind: "Server / Consumer",
        emitter: "Webhook endpoint and queued dispatch",
        color: "var(--chart-1)",
        tags: ["trivium.bot_id", "trivium.bot_name", "trivium.update_id", "trivium.transport"],
    },
    {
        name: "trivium.deduplication.claim",
        kind: "Internal",
        emitter: "Deduplication ingress filter",
        color: "var(--chart-2)",
        tags: ["trivium.bot_id", "trivium.update_id", "trivium.deduplication.result"],
    },
    {
        name: "trivium.update.dispatch",
        kind: "Internal",
        emitter: "Dispatcher, once per update",
        color: "var(--chart-1)",
        tags: [
            "trivium.bot_id",
            "trivium.bot_name",
            "trivium.update_id",
            "trivium.update_kind",
            "trivium.route",
            "trivium.handler",
            "trivium.transport",
            "trivium.outcome",
        ],
    },
    {
        name: "trivium.handler.invocation",
        kind: "Internal",
        emitter: "Matched handler, including fallback",
        color: "var(--chart-5)",
        tags: [
            "trivium.bot_id",
            "trivium.bot_name",
            "trivium.update_id",
            "trivium.update_kind",
            "trivium.route",
            "trivium.handler",
        ],
    },
    {
        name: "trivium.client.request",
        kind: "Client",
        emitter: "Instrumented ITelegramBotClient decorator",
        color: "var(--chart-3)",
        tags: [
            "trivium.bot_id",
            "trivium.bot_name",
            "trivium.client.method",
            "trivium.status",
        ],
    },
];
</script>

<template>
    <ol class="activity-reference" aria-label="Trivium activities and their trace tags">
        <li
            v-for="activity in activities"
            :key="activity.name"
            class="activity-item"
        >
            <div class="activity-summary">
                <div class="activity-head">
                    <span class="activity-dot" :style="{ background: activity.color }" aria-hidden="true"></span>
                    <code class="activity-name">{{ activity.name }}</code>
                </div>
                <div class="activity-meta">
                    <span class="activity-kind">{{ activity.kind }}</span>
                    <span class="activity-emitter">{{ activity.emitter }}</span>
                </div>
            </div>
            <div class="activity-tags" role="group" aria-label="Key tags">
                <code v-for="tag in activity.tags" :key="tag" class="activity-tag">{{ tag }}</code>
            </div>
        </li>
    </ol>
</template>

<style scoped>
.activity-reference {
    display: grid;
    gap: 10px;
    margin: 18px 0;
    padding: 0;
    list-style: none;
}

.activity-item {
    display: grid;
    grid-template-columns: minmax(0, 0.95fr) minmax(0, 1.35fr);
    gap: 10px 18px;
    align-items: start;
    padding: 13px 15px;
    border: 1px solid var(--border);
    border-radius: var(--radius-sm);
    background: var(--bg-elevated);
}

.activity-summary {
    display: flex;
    flex-direction: column;
    gap: 7px;
    min-width: 0;
}

.activity-head {
    display: flex;
    align-items: center;
    gap: 8px;
    min-width: 0;
}

.activity-dot {
    flex: none;
    width: 9px;
    height: 9px;
    border-radius: 2px;
}

.activity-reference .activity-name {
    padding: 0;
    border: 0;
    background: transparent;
    color: var(--text);
    font-family: var(--font-mono);
    font-size: 0.8rem;
    font-weight: 700;
    overflow-wrap: anywhere;
}

.activity-meta {
    display: flex;
    flex-wrap: wrap;
    align-items: baseline;
    gap: 6px 8px;
}

.activity-kind {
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

.activity-emitter {
    color: var(--text-muted);
    font-size: 0.84rem;
    line-height: 1.45;
}

.activity-tags {
    display: flex;
    flex-wrap: wrap;
    gap: 6px;
    align-content: flex-start;
    min-width: 0;
}

.activity-reference .activity-tag {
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
    .activity-item {
        grid-template-columns: 1fr;
    }
}
</style>
