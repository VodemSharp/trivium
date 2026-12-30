<script setup lang="ts">
import { sectionHome, sections, slugToHref } from "~/data/navigation";

interface Props {
    currentSlug?: string;
}

defineProps<Props>();
</script>

<template>
    <nav class="docs-nav" aria-label="Documentation">
        <div v-for="section in sections" :key="section.id" class="sidebar-group">
            <p class="sidebar-title">
                <span class="sidebar-dot" aria-hidden="true"></span>
                <NuxtLink :to="slugToHref(sectionHome(section).slug)">{{ section.title }}</NuxtLink>
            </p>
            <ul class="sidebar-list">
                <li v-for="item in section.items" :key="item.slug">
                    <NuxtLink
                        :to="slugToHref(item.slug)"
                        :aria-current="item.slug === currentSlug ? 'page' : undefined"
                    >
                        {{ item.title }}
                    </NuxtLink>
                </li>
            </ul>
        </div>
    </nav>
</template>

<style scoped>
.sidebar-group + .sidebar-group {
    margin-top: 24px;
}

.sidebar-title {
    display: flex;
    align-items: center;
    gap: 7px;
    margin: 0 0 8px;
    padding: 0 8px;
    font-family: var(--font-mono);
    font-size: 0.68rem;
    font-weight: 700;
    letter-spacing: 0.12em;
    text-transform: uppercase;
}

.sidebar-dot {
    width: 5px;
    height: 5px;
    background: var(--brand);
    flex: none;
}

.sidebar-title a {
    color: var(--text-faint);
    text-decoration: none;
}

.sidebar-title a:hover {
    color: var(--brand-strong);
}

.sidebar-list {
    display: grid;
    gap: 1px;
    margin: 0;
    padding: 0;
    list-style: none;
}

.sidebar-list a {
    display: block;
    padding: 6px 10px;
    border-radius: var(--radius-sm);
    color: var(--text-muted);
    font-size: 0.88rem;
    line-height: 1.4;
    text-decoration: none;
}

.sidebar-list a:hover {
    background: var(--bg-subtle);
    color: var(--text);
}

.sidebar-list a[aria-current="page"] {
    background: var(--brand-soft);
    color: var(--brand-strong);
    font-weight: 600;
}
</style>
