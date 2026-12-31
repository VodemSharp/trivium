<script setup lang="ts">
import { sections } from "~/data/navigation";

const route = useRoute();
const currentSection = computed(() => {
    const path = route.path.replace(/^\/trivium(?=\/|$)/, "");
    const firstSegment = path.split("/").filter(Boolean)[0];

    return sections.find((section) => section.id === firstSegment)?.id;
});
</script>

<template>
    <a class="skip-link" href="#main-content">Skip to content</a>
    <SiteHeader :current-section="currentSection" />
    <main id="main-content">
        <slot />
    </main>
    <SiteFooter />
</template>
