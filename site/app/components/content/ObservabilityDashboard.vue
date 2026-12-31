<script setup lang="ts">
interface Series {
    name: string;
    color: string;
    values: number[];
}

interface StatusItem {
    label: string;
    value: number;
    color: string;
}

const width = 460;
const height = 210;
const left = 38;
const right = 448;
const top = 14;
const bottom = 176;
const barWidth = 40;

function xPosition(index: number, count: number): number {
    return left + (index / Math.max(1, count - 1)) * (right - left);
}

function yPosition(value: number, min: number, max: number): number {
    return bottom - ((value - min) / (max - min)) * (bottom - top);
}

function linePath(values: number[], min: number, max: number): string {
    return values
        .map((value, index) => {
            const command = index === 0 ? "M" : "L";
            return `${command}${xPosition(index, values.length).toFixed(1)} ${yPosition(value, min, max).toFixed(1)}`;
        })
        .join(" ");
}

function areaPath(values: number[], min: number, max: number): string {
    const firstX = xPosition(0, values.length).toFixed(1);
    const lastX = xPosition(values.length - 1, values.length).toFixed(1);
    return `${linePath(values, min, max)} L${lastX} ${bottom} L${firstX} ${bottom} Z`;
}

function statusY(index: number): number {
    return 26 + index * 42;
}

function statusBarWidth(value: number): number {
    return Math.max(3, (value / 100) * 310);
}

const timeLabels = ["-60m", "-50m", "-40m", "-30m", "-20m", "-10m", "now"];

const throughput: Series[] = [
    { name: "main", color: "var(--chart-1)", values: [49, 54, 58, 52, 61, 66, 59] },
    { name: "shop", color: "var(--chart-2)", values: [21, 24, 22, 26, 25, 28, 24] },
];

const latency: Series[] = [
    { name: "dispatch p95", color: "var(--chart-1)", values: [102, 94, 118, 108, 96, 126, 111] },
    { name: "handler p95", color: "var(--chart-3)", values: [72, 68, 88, 79, 70, 94, 82] },
];

const failureRatio = [
    { label: "message", value: 0.4 },
    { label: "callback", value: 1.8 },
    { label: "inline", value: 0.7 },
    { label: "business", value: 0.3 },
    { label: "checkout", value: 2.1 },
];

const statusMix: StatusItem[] = [
    { label: "ok", value: 96.8, color: "var(--chart-2)" },
    { label: "429 too many requests", value: 1.8, color: "var(--chart-3)" },
    { label: "400 bad request", value: 0.9, color: "var(--chart-4)" },
    { label: "5xx / transport", value: 0.5, color: "var(--chart-5)" },
];

const dedupHitRatio = [5.6, 6.4, 5.8, 7.9, 6.9, 8.4, 6.7];
const queueDepth = [14, 22, 36, 52, 43, 26, 17];

const throughputTicks = [0, 20, 40, 60, 80];
const failureRatioTicks = [0, 1, 2, 3];
const latencyTicks = [0, 40, 80, 120, 160];
const ratioTicks = [0, 2.5, 5, 7.5, 10];
const queueTicks = [0, 20, 40, 60, 80];
</script>

<template>
    <div class="dashboard" role="group" aria-label="Illustrative observability dashboard">
        <article class="chart-card">
            <div class="chart-head">
                <h3>Updates received per second</h3>
                <p>Illustrative sample data · two bots in one host</p>
            </div>
            <svg :viewBox="`0 0 ${width} ${height}`" role="img" aria-labelledby="chart-throughput-title">
                <title id="chart-throughput-title">
                    Line chart of updates received per second for bots main and shop over the last hour.
                </title>
                <template v-for="tick in throughputTicks" :key="tick">
                    <path :d="`M${left} ${yPosition(tick, 0, 80)} H${right}`" class="chart-grid" />
                    <text :x="left - 6" :y="yPosition(tick, 0, 80) + 3" text-anchor="end" class="chart-axis">
                        {{ tick }}
                    </text>
                </template>
                <template v-for="(label, index) in timeLabels" :key="label">
                    <text :x="xPosition(index, timeLabels.length)" :y="bottom + 18" text-anchor="middle" class="chart-axis">
                        {{ label }}
                    </text>
                </template>
                <path
                    v-for="series in throughput"
                    :key="series.name"
                    :d="linePath(series.values, 0, 80)"
                    fill="none"
                    :stroke="series.color"
                    stroke-width="2.4"
                    stroke-linejoin="round"
                    stroke-linecap="round"
                />
                <template v-for="series in throughput" :key="`points-${series.name}`">
                    <circle
                        v-for="(value, index) in series.values"
                        :key="`${series.name}-${index}`"
                        :cx="xPosition(index, series.values.length)"
                        :cy="yPosition(value, 0, 80)"
                        r="3"
                        :fill="series.color"
                    />
                </template>
            </svg>
            <ul class="chart-legend">
                <li v-for="series in throughput" :key="series.name">
                    <span class="chart-swatch" :style="`background:${series.color}`"></span>{{ series.name }}
                </li>
            </ul>
            <details class="chart-details">
                <summary>View sample data</summary>
                <table>
                    <thead>
                        <tr>
                            <th>Series</th>
                            <th v-for="label in timeLabels" :key="label">{{ label }}</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-for="series in throughput" :key="series.name">
                            <td>{{ series.name }}</td>
                            <td v-for="(value, index) in series.values" :key="index">{{ value }}</td>
                        </tr>
                    </tbody>
                </table>
            </details>
            <pre class="chart-promql">sum by (trivium_bot_id) (rate(trivium_update_received_count_total[5m]))</pre>
        </article>

        <article class="chart-card">
            <div class="chart-head">
                <h3>Failure ratio by update kind</h3>
                <p>Illustrative sample data · percent of processed updates</p>
            </div>
            <svg :viewBox="`0 0 ${width} ${height}`" role="img" aria-labelledby="chart-failure-title">
                <title id="chart-failure-title">
                    Bar chart of failure ratios by update kind, highest for checkout at 2.1 percent.
                </title>
                <template v-for="tick in failureRatioTicks" :key="tick">
                    <path :d="`M${left} ${yPosition(tick, 0, 3)} H${right}`" class="chart-grid" />
                    <text :x="left - 6" :y="yPosition(tick, 0, 3) + 3" text-anchor="end" class="chart-axis">
                        {{ tick }}%
                    </text>
                </template>
                <template v-for="(item, index) in failureRatio" :key="item.label">
                    <rect
                        :x="left + 34 + index * 78"
                        :y="yPosition(item.value, 0, 3)"
                        :width="barWidth"
                        :height="bottom - yPosition(item.value, 0, 3)"
                        rx="2"
                        fill="var(--chart-3)"
                        opacity="0.88"
                    />
                    <text
                        :x="left + 34 + index * 78 + barWidth / 2"
                        :y="yPosition(item.value, 0, 3) - 6"
                        text-anchor="middle"
                        class="chart-axis"
                    >
                        {{ item.value.toFixed(1) }}%
                    </text>
                    <text
                        :x="left + 34 + index * 78 + barWidth / 2"
                        :y="bottom + 18"
                        text-anchor="middle"
                        class="chart-axis"
                    >
                        {{ item.label }}
                    </text>
                </template>
            </svg>
            <details class="chart-details">
                <summary>View sample data</summary>
                <table>
                    <thead>
                        <tr>
                            <th>Update kind</th>
                            <th>Failure ratio</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-for="item in failureRatio" :key="item.label">
                            <td>{{ item.label }}</td>
                            <td>{{ item.value.toFixed(1) }}%</td>
                        </tr>
                    </tbody>
                </table>
            </details>
            <pre class="chart-promql">sum(rate(trivium_update_failed_count_total[5m])) by (trivium_update_kind)
  / clamp_min(sum(rate(trivium_update_processed_count_total[5m])) by (trivium_update_kind), 1e-9)</pre>
        </article>

        <article class="chart-card">
            <div class="chart-head">
                <h3>Dispatch and handler latency</h3>
                <p>Illustrative sample data · p95 in milliseconds</p>
            </div>
            <svg :viewBox="`0 0 ${width} ${height}`" role="img" aria-labelledby="chart-latency-title">
                <title id="chart-latency-title">
                    Line chart of p95 dispatch and handler latency over the last hour.
                </title>
                <template v-for="tick in latencyTicks" :key="tick">
                    <path :d="`M${left} ${yPosition(tick, 0, 160)} H${right}`" class="chart-grid" />
                    <text :x="left - 6" :y="yPosition(tick, 0, 160) + 3" text-anchor="end" class="chart-axis">
                        {{ tick }}
                    </text>
                </template>
                <template v-for="(label, index) in timeLabels" :key="label">
                    <text :x="xPosition(index, timeLabels.length)" :y="bottom + 18" text-anchor="middle" class="chart-axis">
                        {{ label }}
                    </text>
                </template>
                <path
                    v-for="series in latency"
                    :key="series.name"
                    :d="linePath(series.values, 0, 160)"
                    fill="none"
                    :stroke="series.color"
                    stroke-width="2.4"
                    stroke-linejoin="round"
                    stroke-linecap="round"
                />
            </svg>
            <ul class="chart-legend">
                <li v-for="series in latency" :key="series.name">
                    <span class="chart-swatch" :style="`background:${series.color}`"></span>{{ series.name }}
                </li>
            </ul>
            <details class="chart-details">
                <summary>View sample data</summary>
                <table>
                    <thead>
                        <tr>
                            <th>Series</th>
                            <th v-for="label in timeLabels" :key="label">{{ label }}</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-for="series in latency" :key="series.name">
                            <td>{{ series.name }}</td>
                            <td v-for="(value, index) in series.values" :key="index">{{ value }} ms</td>
                        </tr>
                    </tbody>
                </table>
            </details>
            <pre class="chart-promql">histogram_quantile(0.95, sum(rate(trivium_update_duration_seconds_bucket[5m])) by (le, trivium_transport))
histogram_quantile(0.95, sum(rate(trivium_handler_duration_seconds_bucket[5m])) by (le, trivium_route))</pre>
        </article>

        <article class="chart-card">
            <div class="chart-head">
                <h3>Telegram API status mix</h3>
                <p>Illustrative sample data · percent of client requests</p>
            </div>
            <svg viewBox="0 0 460 210" role="img" aria-labelledby="chart-status-title">
                <title id="chart-status-title">
                    Horizontal bars showing Telegram client request status mix: 96.8 percent ok.
                </title>
                <template v-for="(item, index) in statusMix" :key="item.label">
                    <text x="8" :y="statusY(index) + 14" class="chart-axis">
                        {{ item.label }}
                    </text>
                    <rect x="140" :y="statusY(index)" width="310" height="18" rx="5" fill="var(--bg-subtle)" />
                    <rect
                        x="140"
                        :y="statusY(index)"
                        :width="statusBarWidth(item.value)"
                        height="18"
                        rx="5"
                        :fill="item.color"
                    />
                    <text x="452" :y="statusY(index) + 14" text-anchor="end" class="chart-axis">
                        {{ item.value.toFixed(1) }}%
                    </text>
                </template>
            </svg>
            <details class="chart-details">
                <summary>View sample data</summary>
                <table>
                    <thead>
                        <tr>
                            <th>Status</th>
                            <th>Share</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr v-for="item in statusMix" :key="item.label">
                            <td>{{ item.label }}</td>
                            <td>{{ item.value.toFixed(1) }}%</td>
                        </tr>
                    </tbody>
                </table>
            </details>
            <pre class="chart-promql">sum by (trivium_client_method, trivium_status) (rate(trivium_client_request_count_total[5m]))</pre>
        </article>

        <article class="chart-card">
            <div class="chart-head">
                <h3>Deduplication hit ratio</h3>
                <p>Illustrative sample data · duplicate ÷ (duplicate + accepted)</p>
            </div>
            <svg :viewBox="`0 0 ${width} ${height}`" role="img" aria-labelledby="chart-dedup-title">
                <title id="chart-dedup-title">
                    Area chart of deduplication duplicate hit ratio over the last hour, between 5.6 and 8.4 percent.
                </title>
                <template v-for="tick in ratioTicks" :key="tick">
                    <path :d="`M${left} ${yPosition(tick, 0, 10)} H${right}`" class="chart-grid" />
                    <text :x="left - 6" :y="yPosition(tick, 0, 10) + 3" text-anchor="end" class="chart-axis">
                        {{ tick }}%
                    </text>
                </template>
                <template v-for="(label, index) in timeLabels" :key="label">
                    <text :x="xPosition(index, timeLabels.length)" :y="bottom + 18" text-anchor="middle" class="chart-axis">
                        {{ label }}
                    </text>
                </template>
                <path :d="areaPath(dedupHitRatio, 0, 10)" fill="var(--chart-2)" opacity="0.18" />
                <path
                    :d="linePath(dedupHitRatio, 0, 10)"
                    fill="none"
                    stroke="var(--chart-2)"
                    stroke-width="2.4"
                    stroke-linejoin="round"
                    stroke-linecap="round"
                />
                <circle
                    v-for="(value, index) in dedupHitRatio"
                    :key="index"
                    :cx="xPosition(index, dedupHitRatio.length)"
                    :cy="yPosition(value, 0, 10)"
                    r="3"
                    fill="var(--chart-2)"
                />
            </svg>
            <details class="chart-details">
                <summary>View sample data</summary>
                <table>
                    <thead>
                        <tr>
                            <th v-for="label in timeLabels" :key="label">{{ label }}</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <td v-for="(value, index) in dedupHitRatio" :key="index">{{ value.toFixed(1) }}%</td>
                        </tr>
                    </tbody>
                </table>
            </details>
            <pre class="chart-promql">sum(rate(trivium_deduplication_hit_count_total[5m])) / clamp_min(sum(rate(trivium_deduplication_hit_count_total[5m])) + sum(rate(trivium_deduplication_miss_count_total[5m])), 1e-9)</pre>
        </article>

        <article class="chart-card">
            <div class="chart-head">
                <h3>Webhook queue depth · AfterEnqueue</h3>
                <p>Illustrative sample data · updates waiting · capacity 1000</p>
            </div>
            <svg :viewBox="`0 0 ${width} ${height}`" role="img" aria-labelledby="chart-queue-title">
                <title id="chart-queue-title">
                    Area chart of webhook queue depth over the last hour, peaking at 52 updates.
                </title>
                <template v-for="tick in queueTicks" :key="tick">
                    <path :d="`M${left} ${yPosition(tick, 0, 80)} H${right}`" class="chart-grid" />
                    <text :x="left - 6" :y="yPosition(tick, 0, 80) + 3" text-anchor="end" class="chart-axis">
                        {{ tick }}
                    </text>
                </template>
                <template v-for="(label, index) in timeLabels" :key="label">
                    <text :x="xPosition(index, timeLabels.length)" :y="bottom + 18" text-anchor="middle" class="chart-axis">
                        {{ label }}
                    </text>
                </template>
                <path :d="areaPath(queueDepth, 0, 80)" fill="var(--chart-1)" opacity="0.18" />
                <path
                    :d="linePath(queueDepth, 0, 80)"
                    fill="none"
                    stroke="var(--chart-1)"
                    stroke-width="2.4"
                    stroke-linejoin="round"
                    stroke-linecap="round"
                />
                <circle
                    v-for="(value, index) in queueDepth"
                    :key="index"
                    :cx="xPosition(index, queueDepth.length)"
                    :cy="yPosition(value, 0, 80)"
                    r="3"
                    fill="var(--chart-1)"
                />
            </svg>
            <details class="chart-details">
                <summary>View sample data</summary>
                <table>
                    <thead>
                        <tr>
                            <th v-for="label in timeLabels" :key="label">{{ label }}</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <td v-for="(value, index) in queueDepth" :key="index">{{ value }}</td>
                        </tr>
                    </tbody>
                </table>
            </details>
            <pre class="chart-promql">max by (trivium_bot_name) (trivium_webhook_queue_depth)</pre>
        </article>
    </div>
</template>

<style scoped>
/* Dashboard / charts */

.dashboard {
    display: grid;
    grid-template-columns: minmax(0, 1fr);
    gap: 18px;
    margin: 24px 0;
}

.chart-card {
    display: flex;
    flex-direction: column;
    gap: 10px;
    min-width: 0;
    padding: 17px;
    border: 1px solid var(--border);
    border-radius: var(--radius-sm);
    background: var(--bg-elevated);
}

.chart-card-wide {
    grid-column: 1 / -1;
}

.chart-head h3 {
    margin: 0;
    font-family: var(--font-display);
    font-size: 1.3rem;
    font-weight: 400;
    letter-spacing: 0.015em;
}

.chart-head p {
    margin: 3px 0 0;
    color: var(--text-faint);
    font-family: var(--font-mono);
    font-size: 0.68rem;
}

.chart-card svg {
    width: 100%;
    height: auto;
}

.chart-legend {
    display: flex;
    flex-wrap: wrap;
    gap: 10px 16px;
    margin: 0;
    padding: 0;
    color: var(--text-muted);
    font-size: 0.78rem;
    list-style: none;
}

.chart-legend li {
    display: inline-flex;
    align-items: center;
    gap: 6px;
}

.chart-swatch {
    width: 10px;
    height: 10px;
    border-radius: 2px;
}

.chart-details {
    margin-top: 2px;
    border-top: 1px dashed var(--border);
    padding-top: 8px;
}

.chart-details summary {
    color: var(--text-faint);
    cursor: pointer;
    font-family: var(--font-mono);
    font-size: 0.7rem;
}

.chart-details table {
    width: 100%;
    margin: 8px 0 0;
    border-collapse: collapse;
    font-size: 0.74rem;
}

.chart-details th,
.chart-details td {
    padding: 4px 6px;
    border-bottom: 1px solid var(--border);
    text-align: left;
}

.chart-promql {
    margin: 0;
    padding: 10px 12px;
    overflow-x: auto;
    border: 1px solid var(--border);
    border-radius: var(--radius-sm);
    background: var(--bg-code);
    font-family: var(--font-mono);
    font-size: 0.72rem;
    line-height: 1.5;
}
</style>
