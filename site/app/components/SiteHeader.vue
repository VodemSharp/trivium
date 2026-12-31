<script setup lang="ts">
import { onMounted, ref, watch } from "vue";
import { sectionHome, sections, slugToHref, type NavSection } from "~/data/navigation";

interface Props {
    currentSection?: string;
}

const props = defineProps<Props>();

const route = useRoute();
const withBase = useWithBase();
const githubUrl = "https://github.com/VodemSharp/trivium";
const theme = ref<"light" | "dark">("light");
const mobileNav = ref<HTMLDetailsElement | null>(null);
const mobileNavOpen = ref(false);

onMounted(() => {
    theme.value = document.documentElement.dataset.theme === "dark" ? "dark" : "light";
});

watch(
    () => route.fullPath,
    () => {
        mobileNavOpen.value = false;

        if (mobileNav.value !== null) {
            mobileNav.value.open = false;
        }
    },
);

function toggleTheme(): void {
    const next = theme.value === "dark" ? "light" : "dark";

    document.documentElement.dataset.theme = next;
    theme.value = next;

    try {
        localStorage.setItem("trivium-theme", next);
    } catch {
        // Storage can be unavailable in privacy-restricted browser contexts.
    }
}

function syncMobileNav(): void {
    mobileNavOpen.value = mobileNav.value?.open ?? false;
}

function sectionAriaCurrent(section: NavSection): "page" | "true" | undefined {
    if (props.currentSection !== section.id) {
        return undefined;
    }

    const path = route.path
        .replace(/^\/trivium(?=\/|$)/, "")
        .replace(/^\/+|\/+$/g, "");

    return path === sectionHome(section).slug ? "page" : "true";
}
</script>

<template>
    <header class="site-header">
        <div class="site-header-inner">
            <NuxtLink class="brand" to="/" aria-label="Trivium home">
                <img :src="withBase('/logo.svg')" alt="" width="40" height="40" />
                <span class="brand-copy">
                    <span class="brand-name">Trivium</span>
                    <span class="brand-sub">Telegram bot framework</span>
                </span>
            </NuxtLink>

            <nav class="site-nav" aria-label="Primary">
                <NuxtLink
                    v-for="section in sections"
                    :key="section.id"
                    :to="slugToHref(sectionHome(section).slug)"
                    :aria-current="sectionAriaCurrent(section)"
                >
                    {{ section.title }}
                </NuxtLink>
                <a class="nav-github" :href="githubUrl" target="_blank" rel="noopener noreferrer">
                    GitHub
                    <svg
                        width="11"
                        height="11"
                        viewBox="0 0 12 12"
                        aria-hidden="true"
                        fill="none"
                        stroke="currentColor"
                        stroke-width="1.5"
                    >
                        <path d="M3 9 9 3M4 3h5v5"></path>
                    </svg>
                </a>
            </nav>

            <div class="header-actions">
                <span class="header-edition" aria-hidden="true">Working Timetable</span>
                <button
                    class="theme-toggle"
                    type="button"
                    :aria-label="theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'"
                    :title="theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'"
                    @click="toggleTheme"
                >
                    <svg
                        class="theme-icon-sun"
                        width="15"
                        height="15"
                        viewBox="0 0 24 24"
                        aria-hidden="true"
                        fill="none"
                        stroke="currentColor"
                        stroke-width="1.8"
                    >
                        <circle cx="12" cy="12" r="4"></circle>
                        <path
                            d="M12 2v2m0 16v2M4.9 4.9l1.4 1.4m11.4 11.4 1.4 1.4M2 12h2m16 0h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"
                        ></path>
                    </svg>
                    <svg
                        class="theme-icon-moon"
                        width="15"
                        height="15"
                        viewBox="0 0 24 24"
                        aria-hidden="true"
                        fill="none"
                        stroke="currentColor"
                        stroke-width="1.8"
                    >
                        <path d="M21 12.8A8.5 8.5 0 1 1 11.2 3a7 7 0 0 0 9.8 9.8Z"></path>
                    </svg>
                    <span class="theme-knob" aria-hidden="true"></span>
                </button>
                <details ref="mobileNav" class="mobile-nav" @toggle="syncMobileNav">
                    <summary :aria-label="mobileNavOpen ? 'Close navigation' : 'Open navigation'">
                        <svg
                            width="16"
                            height="16"
                            viewBox="0 0 20 20"
                            aria-hidden="true"
                            fill="none"
                            stroke="currentColor"
                            stroke-width="1.7"
                        >
                            <path d="M3 5.5h14M3 10h14M3 14.5h14"></path>
                        </svg>
                        Menu
                    </summary>
                    <div class="mobile-nav-panel">
                        <NuxtLink
                            v-for="section in sections"
                            :key="section.id"
                            :to="slugToHref(sectionHome(section).slug)"
                        >
                            {{ section.title }}
                        </NuxtLink>
                        <a :href="githubUrl" target="_blank" rel="noopener noreferrer">GitHub</a>
                    </div>
                </details>
            </div>
        </div>
    </header>
</template>

<style scoped>
/* Header */

.site-header {
    position: sticky;
    top: 0;
    z-index: 40;
    border-bottom: 1px solid var(--border);
    background: var(--bg);
}

.site-header-inner {
    display: flex;
    align-items: center;
    gap: 26px;
    width: min(var(--page-width), calc(100% - 56px));
    height: var(--header-height);
    margin: 0 auto;
}

.brand {
    display: inline-flex;
    align-items: center;
    gap: 11px;
    color: var(--text);
    text-decoration: none;
    white-space: nowrap;
}

.brand img {
    width: 40px;
    height: 40px;
}

.brand-copy {
    display: flex;
    flex-direction: column;
    gap: 1px;
}

.brand-name {
    font-family: var(--font-display);
    font-size: 1.85rem;
    line-height: 0.95;
    letter-spacing: 0.015em;
}

.brand-sub {
    color: var(--text-faint);
    font-family: var(--font-mono);
    font-size: 0.6rem;
    font-weight: 700;
    letter-spacing: 0.1em;
    text-transform: uppercase;
}

.site-nav {
    display: flex;
    align-items: center;
    gap: 24px;
    margin-left: auto;
}

.site-nav a {
    padding: 8px 0 6px;
    border-bottom: 2px solid transparent;
    color: var(--text);
    font-size: 0.95rem;
    font-weight: 500;
    text-decoration: none;
    white-space: nowrap;
}

.site-nav a:hover {
    border-bottom-color: var(--brand);
    color: var(--brand-strong);
}

.site-nav a[aria-current] {
    border-bottom-color: var(--brand);
    color: var(--brand-strong);
    font-weight: 600;
}

.nav-github {
    display: inline-flex;
    align-items: center;
    gap: 4px;
}

.header-actions {
    display: flex;
    align-items: center;
    gap: 14px;
    padding-left: 18px;
    border-left: 1px solid var(--border);
}

.header-edition {
    color: var(--brand-strong);
    font-family: var(--font-mono);
    font-size: 0.7rem;
    font-weight: 700;
    letter-spacing: 0.12em;
    text-transform: uppercase;
    white-space: nowrap;
}

.header-edition::before {
    content: "";
    display: inline-block;
    width: 6px;
    height: 6px;
    margin-right: 7px;
    background: var(--brand);
    vertical-align: 1px;
}

.theme-toggle {
    position: relative;
    display: inline-flex;
    align-items: center;
    justify-content: space-between;
    width: 58px;
    height: 30px;
    padding: 0 7px;
    border: 1px solid var(--border);
    border-radius: 999px;
    background: var(--bg-elevated);
    color: var(--text-faint);
    cursor: pointer;
}

.theme-toggle:hover {
    border-color: var(--border-strong);
    color: var(--text);
}

.theme-icon-sun,
.theme-icon-moon {
    position: relative;
    z-index: 1;
}

.theme-knob {
    position: absolute;
    top: 3px;
    left: 3px;
    width: 22px;
    height: 22px;
    border-radius: 50%;
    background: var(--brand-soft);
    border: 1px solid var(--border);
    transition: transform 160ms ease;
}

:root[data-theme="dark"] .theme-knob {
    transform: translateX(28px);
}

:root[data-theme="dark"] .theme-icon-moon {
    color: var(--brand);
}

:root[data-theme="light"] .theme-icon-sun {
    color: var(--brand);
}

.mobile-nav {
    display: none;
    position: relative;
}

.mobile-nav summary {
    display: inline-flex;
    align-items: center;
    gap: 6px;
    height: 34px;
    padding: 0 10px;
    border: 1px solid var(--border);
    border-radius: var(--radius-sm);
    background: var(--bg-elevated);
    color: var(--text);
    cursor: pointer;
    font-size: 0.84rem;
    font-weight: 600;
    list-style: none;
}

.mobile-nav summary::-webkit-details-marker {
    display: none;
}

.mobile-nav-panel {
    position: absolute;
    top: calc(100% + 10px);
    right: 0;
    display: grid;
    gap: 2px;
    min-width: 210px;
    padding: 8px;
    border: 1px solid var(--border);
    border-radius: var(--radius);
    background: var(--bg-elevated);
    box-shadow: var(--shadow);
}

.mobile-nav-panel a {
    padding: 8px 10px;
    border-radius: var(--radius-sm);
    color: var(--text);
    text-decoration: none;
}

.mobile-nav-panel a:hover {
    background: var(--brand-soft);
    color: var(--brand-strong);
}
@media (max-width: 1180px) {
    .header-edition {
        display: none;
    }

    .site-nav {
        gap: 18px;
    }
}

@media (max-width: 980px) {
    .site-nav {
        display: none;
    }

    .mobile-nav {
        display: block;
    }

    .header-actions {
        margin-left: auto;
    }
}

@media (max-width: 720px) {
    .site-header-inner {
        width: min(var(--page-width), calc(100% - 32px));
    }

    .site-header {
        --header-height: 64px;
    }

    .site-header-inner {
        gap: 12px;
        height: 64px;
    }

    .brand img {
        width: 34px;
        height: 34px;
    }

    .brand-name {
        font-size: 1.55rem;
    }

    .brand-sub {
        display: none;
    }

    .header-actions {
        gap: 8px;
        padding-left: 0;
        border-left: 0;
    }
}
</style>
