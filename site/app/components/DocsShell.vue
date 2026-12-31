<script setup lang="ts">
import { sectionForSlug, sectionHome as getSectionHome, slugToHref } from "~/data/navigation";
import type { DocHeading } from "~/types/docs";

interface Props {
    title: string;
    description: string;
    slug: string;
    headings: DocHeading[];
}

const props = defineProps<Props>();
const section = computed(() => sectionForSlug(props.slug));
const index = computed(() => section.value.items.findIndex((item) => item.slug === props.slug));
const previous = computed(() => (index.value > 0 ? section.value.items[index.value - 1] : undefined));
const next = computed(() =>
    index.value < section.value.items.length - 1 ? section.value.items[index.value + 1] : undefined,
);
const toc = computed(() => props.headings.filter((heading) => heading.depth === 2 || heading.depth === 3));
const sectionHome = computed(() => getSectionHome(section.value));
</script>

<template>
    <div class="container docs-shell">
        <aside class="docs-sidebar" aria-label="Documentation sections">
            <NavTree :current-slug="props.slug" />
        </aside>

        <div class="docs-main">
            <details class="mobile-docs-nav">
                <summary>Documentation menu</summary>
                <div class="mobile-docs-nav-inner">
                    <NavTree :current-slug="props.slug" />
                </div>
            </details>

            <nav class="breadcrumbs" aria-label="Breadcrumb">
                <NuxtLink to="/">Home</NuxtLink>
                <span aria-hidden="true">/</span>
                <NuxtLink :to="slugToHref(sectionHome.slug)">{{ section.title }}</NuxtLink>
                <span aria-hidden="true">/</span>
                <span aria-current="page">{{ props.title }}</span>
            </nav>

            <header class="page-header">
                <h1>{{ props.title }}</h1>
                <p>{{ props.description }}</p>
            </header>

            <article class="prose">
                <slot />
            </article>

            <nav v-if="previous !== undefined || next !== undefined" class="pager" aria-label="Previous and next pages">
                <NuxtLink v-if="previous !== undefined" :to="slugToHref(previous.slug)">
                    <span>Previous</span>
                    <strong>{{ previous.title }}</strong>
                </NuxtLink>
                <span v-else />
                <NuxtLink v-if="next !== undefined" :to="slugToHref(next.slug)">
                    <span>Next</span>
                    <strong>{{ next.title }}</strong>
                </NuxtLink>
            </nav>
        </div>

        <aside class="docs-toc" aria-label="On this page">
            <template v-if="toc.length > 0">
                <p class="toc-title">On this page</p>
                <ul class="toc-list">
                    <li v-for="heading in toc" :key="heading.id" :class="heading.depth === 3 ? 'toc-depth-3' : undefined">
                        <a :href="`#${heading.id}`">{{ heading.text }}</a>
                    </li>
                </ul>
            </template>
        </aside>
    </div>
</template>

<style scoped>
/* Docs shell */

.docs-shell {
    display: grid;
    grid-template-columns: 248px minmax(0, 1fr) 210px;
    gap: 42px;
    align-items: start;
    padding: 34px 0 76px;
}

.docs-sidebar {
    position: sticky;
    top: calc(var(--header-height) + 24px);
    max-height: calc(100vh - var(--header-height) - 40px);
    overflow-y: auto;
    padding-right: 12px;
    border-right: 1px solid var(--rule);
}

.docs-main {
    min-width: 0;
}

.breadcrumbs {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 8px;
    margin-bottom: 18px;
    color: var(--text-faint);
    font-family: var(--font-mono);
    font-size: 0.7rem;
    letter-spacing: 0.02em;
}

.breadcrumbs a {
    color: inherit;
    text-decoration: none;
}

.breadcrumbs a:hover {
    color: var(--brand-strong);
}

.page-header {
    padding-bottom: 22px;
    margin-bottom: 28px;
    border-bottom: 1px solid var(--border-strong);
}

.page-header h1 {
    margin: 0;
    font-family: var(--font-display);
    font-size: clamp(2.7rem, 4.8vw, 4rem);
    font-weight: 400;
    line-height: 0.98;
    letter-spacing: 0.01em;
}

.page-header p {
    max-width: 72ch;
    margin: 12px 0 0;
    color: var(--text-muted);
    font-size: 1.04rem;
}

.docs-toc {
    position: sticky;
    top: calc(var(--header-height) + 24px);
    max-height: calc(100vh - var(--header-height) - 40px);
    overflow-y: auto;
}

.toc-title {
    margin: 0 0 10px;
    color: var(--text-faint);
    font-family: var(--font-mono);
    font-size: 0.66rem;
    font-weight: 700;
    letter-spacing: 0.12em;
    text-transform: uppercase;
}

.toc-list {
    display: grid;
    gap: 2px;
    margin: 0;
    padding: 0 0 0 12px;
    border-left: 1px solid var(--border);
    list-style: none;
}

.toc-list li {
    margin: 0;
}

.toc-list a {
    display: block;
    padding: 3px 0;
    color: var(--text-muted);
    font-size: 0.82rem;
    line-height: 1.4;
    text-decoration: none;
}

.toc-list a:hover {
    color: var(--brand-strong);
}

.toc-depth-3 {
    padding-left: 11px;
}

.pager {
    display: grid;
    grid-template-columns: repeat(2, minmax(0, 1fr));
    gap: 14px;
    margin-top: 52px;
    padding-top: 24px;
    border-top: 1px solid var(--border-strong);
}

.pager a {
    display: block;
    padding: 14px 16px;
    border: 1px solid var(--border);
    border-radius: var(--radius-sm);
    background: var(--bg-elevated);
    text-decoration: none;
    transition: border-color 140ms ease;
}

.pager a:hover {
    border-color: var(--brand);
}

.pager span {
    display: block;
    color: var(--text-faint);
    font-family: var(--font-mono);
    font-size: 0.65rem;
    font-weight: 700;
    letter-spacing: 0.1em;
    text-transform: uppercase;
}

.pager strong {
    display: block;
    margin-top: 3px;
    color: var(--text);
    font-size: 0.96rem;
    font-weight: 600;
}

.pager a:last-child {
    text-align: right;
}

.mobile-docs-nav {
    display: none;
    margin-bottom: 20px;
    border: 1px solid var(--border);
    border-radius: var(--radius-sm);
    background: var(--bg-elevated);
}

.mobile-docs-nav summary {
    padding: 11px 13px;
    color: var(--text);
    cursor: pointer;
    font-size: 0.9rem;
    font-weight: 600;
    list-style: none;
}

.mobile-docs-nav summary::-webkit-details-marker {
    display: none;
}

.mobile-docs-nav-inner {
    padding: 0 13px 14px;
    border-top: 1px solid var(--border);
}
@media (max-width: 1180px) {
    .docs-shell {
        grid-template-columns: 224px minmax(0, 1fr);
        gap: 34px;
    }

    .docs-toc {
        display: none;
    }
}

@media (max-width: 980px) {
    .docs-shell {
        display: block;
        padding-top: 24px;
    }

    .docs-sidebar {
        display: none;
    }

    .mobile-docs-nav {
        display: block;
    }
}

@media (max-width: 720px) {
    .docs-shell {
        padding-bottom: 48px;
    }

    .page-header h1 {
        font-size: clamp(2.6rem, 13vw, 3.6rem);
    }

    .pager {
        grid-template-columns: 1fr;
    }

    .pager a:last-child {
        text-align: left;
    }
}
</style>
