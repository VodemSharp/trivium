<script setup lang="ts">
interface Props {
    type?: "note" | "tip" | "warning" | "security";
    title?: string;
}

const props = withDefaults(defineProps<Props>(), {
    type: "note",
    title: undefined,
});

const defaultTitles = {
    note: "Note",
    tip: "Tip",
    warning: "Warning",
    security: "Security",
};

const resolvedTitle = computed(() => props.title ?? defaultTitles[props.type]);
</script>

<template>
    <aside :class="`callout callout-${props.type}`">
        <p class="callout-title">{{ resolvedTitle }}</p>
        <div class="callout-body">
            <slot />
        </div>
    </aside>
</template>

<style scoped>
.callout {
    margin: 22px 0;
    padding: 15px 17px;
    border: 1px solid var(--border);
    border-radius: var(--radius-sm);
    background: var(--bg-elevated);
}

.callout .callout-title {
    display: flex;
    align-items: center;
    gap: 7px;
    margin: 0 0 7px;
    font-family: var(--font-mono);
    font-size: 0.7rem;
    font-weight: 700;
    letter-spacing: 0.09em;
    text-transform: uppercase;
}

.callout-title::before {
    content: "";
    width: 6px;
    height: 6px;
    background: var(--info);
}

.callout-body > :deep(:first-child) {
    margin-top: 0;
}

.callout-body > :deep(:last-child) {
    margin-bottom: 0;
}

.callout-body > :deep(:first-child pre),
.callout-body > :deep(:first-child .code-shell) {
    margin-top: 0;
}

.callout-body > :deep(:last-child pre),
.callout-body > :deep(:last-child .code-shell) {
    margin-bottom: 0;
}

.callout-note {
    border-color: var(--info);
    background: var(--info-soft);
}

.callout-note .callout-title {
    color: var(--info);
}

.callout-tip {
    border-color: var(--ok);
    background: var(--ok-soft);
}

.callout-tip .callout-title {
    color: var(--ok);
}

.callout-tip .callout-title::before {
    background: var(--ok);
}

.callout-warning {
    border-color: var(--warn);
    background: var(--warn-soft);
}

.callout-warning .callout-title {
    color: var(--warn);
}

.callout-warning .callout-title::before {
    background: var(--warn);
}

.callout-security {
    border-color: var(--danger);
    background: var(--danger-soft);
}

.callout-security .callout-title {
    color: var(--danger);
}

.callout-security .callout-title::before {
    background: var(--danger);
}
</style>
