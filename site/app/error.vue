<script setup lang="ts">
import type { NuxtError } from "#app";

defineProps<{ error: NuxtError }>();
const withBase = useWithBase();

usePageHead({
    title: "Page not found · Trivium",
    description: "The page you were looking for does not exist.",
    canonicalPath: "/404/",
});
</script>

<template>
    <NuxtLayout>
        <div class="not-found">
            <div>
                <p class="not-found-code">404</p>
                <h1>This route has no handler.</h1>
                <p>
                    The page moved, never existed, or was retired. Head back to the documentation home or jump straight
                    to the quickstart.
                </p>
                <div class="hero-actions not-found-actions">
                    <a class="button button-primary" :href="withBase('/')">Documentation home</a>
                    <a class="button button-secondary" :href="withBase('/quickstart/')">Quickstart</a>
                </div>
            </div>
        </div>
    </NuxtLayout>
</template>

<style scoped>
.not-found {
    display: grid;
    place-items: center;
    min-height: calc(100vh - var(--header-height) - 130px);
    padding: 64px 20px;
    text-align: center;
}

.not-found-code {
    margin: 0;
    color: var(--brand-strong);
    font-family: var(--font-mono);
    font-size: 0.78rem;
    font-weight: 700;
    letter-spacing: 0.14em;
}

.not-found h1 {
    margin: 12px 0 10px;
    font-family: var(--font-display);
    font-size: clamp(2.7rem, 6vw, 4.2rem);
    font-weight: 400;
    line-height: 1;
}

.not-found p {
    max-width: 500px;
    margin: 0 auto 24px;
    color: var(--text-muted);
}

.hero-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 11px;
}

.not-found-actions {
    justify-content: center;
}
</style>
