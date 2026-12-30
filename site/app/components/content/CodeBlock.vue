<script setup lang="ts">
import { computed, onBeforeUnmount, ref } from "vue";
import type { CodeLanguage } from "~/types/docs";

interface Props {
    code: string;
    lang?: CodeLanguage;
    title?: string;
    filename?: string;
}

const props = withDefaults(defineProps<Props>(), {
    lang: "csharp",
    title: undefined,
    filename: undefined,
});

function hashString(value: string): string {
    let hash = 2166136261;

    for (let index = 0; index < value.length; index += 1) {
        hash ^= value.charCodeAt(index);
        hash = Math.imul(hash, 16777619);
    }

    return (hash >>> 0).toString(36);
}

const key = `code:${props.lang}:${props.code.length}:${hashString(props.code)}`;
const { data: highlighted } = useAsyncData(
    key,
    async () => {
        if (!import.meta.server) {
            return "";
        }

        const { highlightCode } = await import("~/lib/highlighter");

        return highlightCode(props.code, props.lang);
    },
);

const shell = ref<HTMLElement | null>(null);
const copyLabel = ref<"Copy" | "Copied" | "Copy failed">("Copy");
const copyAriaLabel = computed(() => {
    if (copyLabel.value === "Copied") {
        return "Copied to clipboard";
    }

    if (copyLabel.value === "Copy failed") {
        return "Copy failed";
    }

    return "Copy code";
});
let resetTimer: number | undefined;

async function copyCode(): Promise<void> {
    if (resetTimer !== undefined) {
        window.clearTimeout(resetTimer);
        resetTimer = undefined;
    }

    const code = shell.value?.querySelector("code");

    if (code === null || code === undefined) {
        return;
    }

    let nextLabel: "Copied" | "Copy failed";

    try {
        await navigator.clipboard.writeText(code.innerText);
        nextLabel = "Copied";
    } catch {
        nextLabel = "Copy failed";
    }

    copyLabel.value = nextLabel;
    resetTimer = window.setTimeout(() => {
        copyLabel.value = "Copy";
        resetTimer = undefined;
    }, 1500);
}

onBeforeUnmount(() => {
    if (resetTimer !== undefined) {
        window.clearTimeout(resetTimer);
    }
});
</script>

<template>
    <div v-if="props.title !== undefined || props.filename !== undefined" class="snippet">
        <div class="snippet-header">
            <span>{{ props.title ?? "Example" }}</span>
            <span v-if="props.filename !== undefined">{{ props.filename }}</span>
        </div>
        <div v-if="highlighted" ref="shell" class="code-shell">
            <div v-html="highlighted"></div>
            <button
                type="button"
                class="copy-button"
                :class="{ 'is-copied': copyLabel === 'Copied', 'is-copy-failed': copyLabel === 'Copy failed' }"
                :aria-label="copyAriaLabel"
                :title="copyAriaLabel"
                @click="copyCode"
            >
                <svg viewBox="0 0 16 16" aria-hidden="true">
                    <g class="copy-glyph-copy">
                        <rect x="5.2" y="5.2" width="7.8" height="8.8" rx="1.4"></rect>
                        <path d="M10.8 5.2V3.8a1.4 1.4 0 0 0-1.4-1.4H4.1a1.4 1.4 0 0 0-1.4 1.4v7.3a1.4 1.4 0 0 0 1.4 1.4H5"></path>
                    </g>
                    <g class="copy-glyph-check">
                        <path d="m3.2 8.3 3 3 6.6-6.8"></path>
                    </g>
                    <g class="copy-glyph-fail">
                        <path d="M8 3.8v4.8"></path>
                        <path d="M8 11.3v.9"></path>
                    </g>
                </svg>
                <span class="visually-hidden" aria-live="polite">{{
                    copyLabel === "Copy" ? "" : copyLabel
                }}</span>
            </button>
        </div>
    </div>
    <div v-else-if="highlighted" class="code-block">
        <div ref="shell" class="code-shell">
            <div v-html="highlighted"></div>
            <button
                type="button"
                class="copy-button"
                :class="{ 'is-copied': copyLabel === 'Copied', 'is-copy-failed': copyLabel === 'Copy failed' }"
                :aria-label="copyAriaLabel"
                :title="copyAriaLabel"
                @click="copyCode"
            >
                <svg viewBox="0 0 16 16" aria-hidden="true">
                    <g class="copy-glyph-copy">
                        <rect x="5.2" y="5.2" width="7.8" height="8.8" rx="1.4"></rect>
                        <path d="M10.8 5.2V3.8a1.4 1.4 0 0 0-1.4-1.4H4.1a1.4 1.4 0 0 0-1.4 1.4v7.3a1.4 1.4 0 0 0 1.4 1.4H5"></path>
                    </g>
                    <g class="copy-glyph-check">
                        <path d="m3.2 8.3 3 3 6.6-6.8"></path>
                    </g>
                    <g class="copy-glyph-fail">
                        <path d="M8 3.8v4.8"></path>
                        <path d="M8 11.3v.9"></path>
                    </g>
                </svg>
                <span class="visually-hidden" aria-live="polite">{{
                    copyLabel === "Copy" ? "" : copyLabel
                }}</span>
            </button>
        </div>
    </div>
</template>

<style scoped>
.code-shell {
    position: relative;
    margin: 18px 0;
}

.code-shell :deep(pre) {
    margin: 0;
}

.snippet .code-shell {
    margin: 0;
}

.copy-button {
    position: absolute;
    top: 8px;
    right: 8px;
    display: inline-flex;
    align-items: center;
    justify-content: center;
    width: 26px;
    height: 26px;
    padding: 0;
    border: 1px solid var(--border);
    border-radius: 5px;
    background: var(--bg-elevated);
    color: var(--text-muted);
    cursor: pointer;
    opacity: 0;
    transition:
        border-color 120ms ease,
        color 120ms ease,
        opacity 120ms ease;
}

.copy-button svg {
    width: 13px;
    height: 13px;
    fill: none;
    stroke: currentColor;
    stroke-linecap: round;
    stroke-linejoin: round;
    stroke-width: 1.3;
}

.copy-button:hover {
    color: var(--text);
}

.copy-button.is-copied {
    border-color: var(--ok);
    color: var(--ok);
}

.copy-button.is-copy-failed {
    border-color: var(--danger);
    color: var(--danger);
}

.code-shell:hover .copy-button,
.copy-button:focus-visible {
    opacity: 0.94;
}

@media (hover: none) {
    .copy-button {
        opacity: 0.84;
    }
}

.snippet {
    margin: 20px 0;
    overflow: hidden;
    border: 1px solid var(--border);
    border-radius: var(--radius-sm);
    background: var(--bg-code);
}

.snippet-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 12px;
    padding: 8px 14px;
    border-bottom: 1px solid var(--border);
    background: var(--bg-subtle);
    color: var(--text-faint);
    font-family: var(--font-mono);
    font-size: 0.72rem;
    font-weight: 700;
}

.snippet :deep(pre) {
    margin: 0;
    padding: 17px 18px;
    border: 0;
    border-radius: 0;
}

.snippet .copy-button {
    top: 8px;
}
</style>
