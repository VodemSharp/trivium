<script setup lang="ts">
import { itemForSlug } from "~/data/navigation";
import type { DocHeading } from "~/types/docs";

interface Props {
    slug: string;
    title: string;
    description: string;
    headings: DocHeading[];
}

const props = defineProps<Props>();

if (itemForSlug(props.slug) === undefined) {
    throw new Error(`Documentation page is not listed in site/app/data/navigation.ts: ${props.slug}`);
}

usePageHead({
    title: `${props.title} · Trivium`,
    description: props.description,
    canonicalPath: `/${props.slug}/`,
});
</script>

<template>
    <DocsShell :title="props.title" :description="props.description" :slug="props.slug" :headings="props.headings">
        <slot />
    </DocsShell>
</template>
