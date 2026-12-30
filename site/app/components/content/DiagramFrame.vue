<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref, useId } from "vue";
import { makeBackgroundInert } from "~/utils/backgroundInert";

interface Props {
    label: string;
    aspectRatio: number;
}

const props = defineProps<Props>();
const expanded = ref(false);
const root = ref<HTMLElement | null>(null);
const expandButton = ref<HTMLButtonElement | null>(null);
const frameId = useId();
const frameStyle = computed(() => ({ "--diagram-ratio": String(props.aspectRatio) }));
let lastFocusedBeforeExpand: HTMLElement | null = null;
let scrollYBeforeExpand = 0;
let restoreBackground: (() => void) | undefined;

function setExpanded(next: boolean): void {
    if (expanded.value === next) {
        return;
    }

    if (next) {
        scrollYBeforeExpand = window.scrollY;

        const active = document.activeElement;
        lastFocusedBeforeExpand = active instanceof HTMLElement ? active : null;
    }

    expanded.value = next;
    document.documentElement.classList.toggle("diagram-expanded", next);

    if (next) {
        if (root.value !== null) {
            restoreBackground = makeBackgroundInert(root.value as unknown as Element);
        }

        window.requestAnimationFrame(() => {
            expandButton.value?.focus({ preventScroll: true });
        });
    } else {
        restoreBackground?.();
        restoreBackground = undefined;

        window.requestAnimationFrame(() => {
            window.scrollTo({ top: scrollYBeforeExpand, behavior: "auto" });

            const previous = lastFocusedBeforeExpand;
            lastFocusedBeforeExpand = null;

            if (previous !== null && document.contains(previous)) {
                previous.focus({ preventScroll: true });
            } else {
                expandButton.value?.focus({ preventScroll: true });
            }
        });
    }
}

function handleKeydown(event: KeyboardEvent): void {
    if (!expanded.value) {
        return;
    }

    if (event.key === "Escape") {
        event.preventDefault();
        setExpanded(false);
        return;
    }

    if (event.key === "Tab") {
        event.preventDefault();
        expandButton.value?.focus({ preventScroll: true });
    }
}

function handleBackdropClick(event: MouseEvent): void {
    if (expanded.value && event.target === root.value) {
        setExpanded(false);
    }
}

onMounted(() => {
    document.addEventListener("keydown", handleKeydown);
});

onBeforeUnmount(() => {
    document.removeEventListener("keydown", handleKeydown);
    document.documentElement.classList.remove("diagram-expanded");
    restoreBackground?.();
    restoreBackground = undefined;
});
</script>

<template>
    <div
        :id="frameId"
        ref="root"
        class="diagram-frame"
        :class="{ 'is-expanded': expanded }"
        :style="frameStyle"
        :role="expanded ? 'dialog' : undefined"
        :aria-modal="expanded ? 'true' : undefined"
        :aria-label="expanded ? props.label : undefined"
        @click="handleBackdropClick"
    >
        <div class="diagram-tools">
            <button
                ref="expandButton"
                type="button"
                class="diagram-expand"
                :aria-controls="frameId"
                :aria-expanded="expanded"
                aria-haspopup="dialog"
                :aria-label="expanded ? 'Close expanded diagram' : `Expand diagram: ${props.label}`"
                :title="expanded ? 'Close expanded diagram' : `Expand diagram: ${props.label}`"
                @click="setExpanded(!expanded)"
            >
                <svg class="diagram-expand-icon diagram-expand-icon-open" viewBox="0 0 16 16" aria-hidden="true">
                    <path d="M9.5 2.5H13.5V6.5M13.5 2.5 9 7M6.5 13.5H2.5V9.5M2.5 13.5 7 9"></path>
                </svg>
                <svg class="diagram-expand-icon diagram-expand-icon-close" viewBox="0 0 16 16" aria-hidden="true">
                    <path d="m3.5 3.5 9 9M12.5 3.5l-9 9"></path>
                </svg>
                <span>{{ expanded ? "Close" : "Expand" }}</span>
            </button>
        </div>
        <figure class="diagram">
            <div class="diagram-scroll">
                <slot />
            </div>
            <figcaption><slot name="caption" /></figcaption>
        </figure>
    </div>
</template>

<style scoped>
.diagram-frame {
    position: relative;
    margin: 24px 0;
}

.diagram-tools {
    position: absolute;
    top: 10px;
    right: 10px;
    z-index: 1;
    display: flex;
    justify-content: flex-end;
}

.diagram {
    margin: 0;
    padding: 40px 18px 18px;
    border: 1px solid var(--border);
    border-radius: var(--radius-sm);
    background:
        linear-gradient(to right, var(--grid-line) 1px, transparent 1px),
        linear-gradient(to bottom, var(--grid-line) 1px, transparent 1px),
        var(--bg-elevated);
    background-size: 32px 32px;
}

.diagram-frame.is-expanded {
    position: fixed;
    inset: 0;
    z-index: 100;
    display: flex;
    align-items: center;
    justify-content: center;
    width: 100vw;
    margin: 0;
    padding: 48px 20px 20px;
    background: color-mix(in srgb, var(--bg) 86%, transparent);
    overscroll-behavior: contain;
    -webkit-backdrop-filter: blur(8px);
    backdrop-filter: blur(8px);
}

.diagram-frame.is-expanded .diagram {
    width: min(1400px, calc(100vw - 40px), calc((100dvh - 150px) * var(--diagram-ratio) + 42px));
    padding: 20px;
    border-radius: 14px;
    box-shadow: 0 28px 70px rgba(11, 24, 43, 0.28);
}

@media (max-width: 900px) {
    .diagram-frame.is-expanded .diagram-scroll {
        overflow-x: auto;
        overscroll-behavior-x: contain;
        scrollbar-width: thin;
    }

    .diagram-frame.is-expanded .diagram-scroll :deep(svg) {
        min-width: min(760px, calc((100dvh - 150px) * var(--diagram-ratio)));
    }
}

.diagram :deep(svg) {
    width: 100%;
    height: auto;
}

.diagram figcaption {
    margin-top: 12px;
    color: var(--text-faint);
    font-family: var(--font-mono);
    font-size: 0.7rem;
    line-height: 1.45;
}

.diagram-expand {
    display: inline-flex;
    align-items: center;
    gap: 6px;
    padding: 4px 8px;
    border: 1px solid var(--border);
    border-radius: 6px;
    background: transparent;
    color: var(--text-muted);
    font-family: var(--font-mono);
    font-size: 0.6rem;
    font-weight: 700;
    letter-spacing: 0.08em;
    line-height: 1.2;
    text-transform: uppercase;
    cursor: pointer;
    transition:
        background-color 120ms ease,
        border-color 120ms ease,
        color 120ms ease;
}

.diagram-expand:hover {
    border-color: var(--brand);
    background: var(--brand-soft);
    color: var(--brand-strong);
}

.diagram-expand:focus-visible {
    outline: 2px solid var(--brand);
    outline-offset: 2px;
}

.diagram-expand svg {
    flex: none;
    width: 12px;
    height: 12px;
    fill: none;
    stroke: currentColor;
    stroke-linecap: round;
    stroke-linejoin: round;
    stroke-width: 1.5;
}

.diagram-expand-icon-close {
    display: none;
}

.diagram-frame.is-expanded .diagram-tools {
    position: absolute;
    top: 14px;
    right: 20px;
    bottom: auto;
    z-index: 14;
    margin: 0;
    pointer-events: none;
}

.diagram-frame.is-expanded .diagram-expand {
    border-color: var(--border-strong);
    background: var(--bg-elevated);
    box-shadow: 0 2px 10px rgba(11, 24, 43, 0.14);
    color: var(--text);
    pointer-events: auto;
}

.diagram-frame.is-expanded .diagram-expand:hover {
    border-color: var(--brand);
    background: var(--brand-soft);
    color: var(--brand-strong);
}

.diagram-frame.is-expanded .diagram-expand-icon-open {
    display: none;
}

.diagram-frame.is-expanded .diagram-expand-icon-close {
    display: block;
}

@media (max-width: 720px) {
    .diagram {
        padding: 40px 12px 12px;
    }

    .diagram-frame.is-expanded {
        padding: 46px 8px 8px;
    }

    .diagram-frame.is-expanded .diagram-tools {
        top: 10px;
        right: 12px;
    }

    .diagram-frame.is-expanded .diagram {
        width: min(1400px, calc(100vw - 16px), calc((100dvh - 150px) * var(--diagram-ratio) + 22px));
        padding: 10px;
        border-radius: 10px;
    }

    .diagram-frame.is-expanded .diagram figcaption {
        margin-top: 8px;
    }
}
</style>
