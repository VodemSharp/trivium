<script setup lang="ts">
const destinations = [
    {
        number: "01",
        title: "Concepts",
        description: "One update, one route, one handler — compiled at build time.",
        href: "/concepts/",
        action: "Read the model",
    },
    {
        number: "02",
        title: "Quickstart",
        description: "From empty project to a running bot, the supported way.",
        href: "/quickstart/",
        action: "Create a bot",
    },
    {
        number: "03",
        title: "Cookbook",
        description: "Real bot patterns, solved end to end and ready to adapt.",
        href: "/cookbook/",
        action: "Browse recipes",
    },
    {
        number: "04",
        title: "Operations",
        description: "Deploy, scale and observe polling or webhook bots — the production runbook.",
        href: "/operations/",
        action: "Run in production",
    },
];

const title = "Trivium — When /start isn't enough";
const description =
    "Trivium is an application-layer framework for serious Telegram bots: deterministic routing, compiled dispatch and production-ready hosting without hand-wired plumbing.";

usePageHead({
    title,
    description,
    canonicalPath: "/",
});
</script>

<template>
    <div class="container home-shell">
        <section class="home-hero" aria-labelledby="home-title">
            <div class="home-copy">
                <p class="home-kicker">
                    <span class="rule-dot" aria-hidden="true"></span>Trivium — routing, dispatch and hosting
                </p>
                <h1 id="home-title" class="home-title">
                    <span class="title-line">When <em>/start</em></span>
                    <span class="title-line">isn't enough.</span>
                </h1>
                <p class="home-lead">
                    Trivium is an <span class="nowrap">application-layer</span> framework for serious Telegram bots:
                    deterministic routing, compiled dispatch
                    <span class="nowrap">and production-ready</span> hosting without
                    <span class="nowrap">hand-wired</span> plumbing.
                </p>
                <div class="home-actions">
                    <NuxtLink class="button button-primary" to="/quickstart/">
                        Start building <span aria-hidden="true">→</span>
                    </NuxtLink>
                    <NuxtLink class="button button-secondary" to="/concepts/how-it-works/">
                        See how it works <span aria-hidden="true">→</span>
                    </NuxtLink>
                </div>
            </div>

            <div class="home-preview" data-preview-shell>
                <div class="preview-tools">
                    <button
                        type="button"
                        class="preview-expand"
                        data-preview-expand
                        aria-controls="pass-shop-preview"
                        aria-expanded="false"
                        aria-haspopup="dialog"
                        aria-label="Expand preview"
                    >
                        <svg class="preview-expand-icon preview-expand-icon-open" viewBox="0 0 16 16" aria-hidden="true">
                            <path d="M9.5 2.5H13.5V6.5M13.5 2.5 9 7M6.5 13.5H2.5V9.5M2.5 13.5 7 9"></path>
                        </svg>
                        <svg class="preview-expand-icon preview-expand-icon-close" viewBox="0 0 16 16" aria-hidden="true">
                            <path d="m3.5 3.5 9 9M12.5 3.5l-9 9"></path>
                        </svg>
                        <span data-preview-expand-label>Expand</span>
                    </button>
                </div>
                <ProductPreview />
            </div>
        </section>

        <nav class="home-destinations" aria-label="Documentation sections">
            <NuxtLink v-for="destination in destinations" :key="destination.href" class="destination" :to="destination.href">
                <span class="destination-number">{{ destination.number }}</span>
                <span class="destination-title">{{ destination.title }}</span>
                <span class="destination-description">{{ destination.description }}</span>
                <span class="destination-action">
                    {{ destination.action }} <span aria-hidden="true">→</span>
                </span>
            </NuxtLink>
        </nav>
    </div>
</template>

<style scoped>
.rule-dot {
    display: inline-block;
    width: 6px;
    height: 6px;
    margin-right: 9px;
    background: var(--brand);
    vertical-align: 2px;
}

/* Landing */

.home-shell {
    --home-rule: color-mix(in srgb, var(--ink) 28%, transparent);
    --home-rule-strong: color-mix(in srgb, var(--ink) 46%, transparent);
    padding-bottom: 48px;
}

.home-hero {
    display: grid;
    grid-template-columns: minmax(0, 0.93fr) minmax(0, 1.07fr);
    gap: clamp(32px, 5.5vw, 84px);
    align-items: start;
    padding: clamp(38px, 5.5vw, 74px) 0 44px;
}

.home-copy {
    padding-top: clamp(4px, 2vw, 26px);
}

.home-kicker {
    display: flex;
    align-items: center;
    margin: 0 0 22px;
    color: var(--brand-strong);
    font-family: var(--font-mono);
    font-size: 0.72rem;
    font-weight: 700;
    letter-spacing: 0.12em;
    text-transform: uppercase;
}

.home-kicker::after {
    content: "";
    width: 46px;
    height: 1px;
    margin-left: 12px;
    background: var(--border);
}

.home-title {
    margin: 0;
    font-family: var(--font-display);
    font-size: clamp(4rem, 8.2vw, 7.75rem);
    font-weight: 400;
    line-height: 0.88;
    letter-spacing: 0.005em;
    color: var(--ink);
}

.title-line {
    display: block;
}

.home-title em {
    color: var(--brand);
    font-style: normal;
}

.home-lead {
    max-width: 570px;
    margin: 25px 0 0;
    color: var(--text-muted);
    font-size: clamp(1.04rem, 1.35vw, 1.2rem);
    line-height: 1.58;
    text-wrap: balance;
}

.home-actions {
    display: flex;
    flex-wrap: wrap;
    gap: 11px;
    margin-top: 28px;
}

.home-preview {
    position: relative;
    min-width: 0;
}

.preview-tools {
    position: absolute;
    top: 10px;
    right: 10px;
    z-index: 12;
    display: flex;
    justify-content: flex-end;
}

.preview-expand {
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

.preview-expand:hover {
    border-color: var(--brand);
    background: var(--brand-soft);
    color: var(--brand-strong);
}

.preview-expand:focus-visible {
    outline: 2px solid var(--brand);
    outline-offset: 2px;
}

.preview-expand svg {
    flex: none;
    width: 12px;
    height: 12px;
    fill: none;
    stroke: currentColor;
    stroke-linecap: round;
    stroke-linejoin: round;
    stroke-width: 1.5;
}

.preview-expand-icon-close {
    display: none;
}

.home-destinations {
    display: grid;
    grid-template-columns: repeat(4, minmax(0, 1fr));
    border-top: 1px solid var(--home-rule-strong);
}

.destination {
    display: flex;
    flex-direction: column;
    align-items: flex-start;
    min-height: 190px;
    padding: 22px 24px 20px 0;
    border-right: 1px solid var(--home-rule);
    color: var(--text);
    text-decoration: none;
}

.destination + .destination {
    padding-left: 24px;
}

.destination:last-child {
    border-right: 0;
    padding-right: 0;
}

.destination-number {
    color: var(--brand);
    font-family: var(--font-mono);
    font-size: 0.72rem;
    font-weight: 700;
    letter-spacing: 0.08em;
}

.destination-title {
    margin-top: 9px;
    font-family: var(--font-display);
    font-size: clamp(1.75rem, 2.6vw, 2.35rem);
    line-height: 1;
    letter-spacing: 0.02em;
}

.destination-description {
    margin-top: 10px;
    color: var(--text-muted);
    font-size: 0.9rem;
    line-height: 1.5;
}

.destination-action {
    display: inline-flex;
    align-items: center;
    gap: 8px;
    margin-top: auto;
    padding-top: 18px;
    color: var(--brand-strong);
    font-family: var(--font-mono);
    font-size: 0.68rem;
    font-weight: 700;
    letter-spacing: 0.08em;
    text-transform: uppercase;
}

.destination:hover .destination-title {
    color: var(--brand-strong);
}

.destination:hover .destination-action span {
    transform: translateX(3px);
}

.destination-action span {
    transition: transform 140ms ease;
}

.home-preview.is-expanded {
    position: fixed;
    inset: 0;
    z-index: 100;
    display: flex;
    align-items: center;
    justify-content: center;
    padding: 48px 20px 20px;
    background: color-mix(in srgb, var(--bg) 86%, transparent);
    overscroll-behavior: contain;
    -webkit-backdrop-filter: blur(8px);
    backdrop-filter: blur(8px);
}

.home-preview.is-expanded .preview-tools {
    position: absolute;
    top: 14px;
    right: 20px;
    bottom: auto;
    z-index: 14;
    margin: 0;
    pointer-events: none;
}

.home-preview.is-expanded .preview-expand {
    border-color: var(--border-strong);
    background: var(--bg-elevated);
    box-shadow: 0 2px 10px rgba(11, 24, 43, 0.14);
    color: var(--text);
    pointer-events: auto;
}

.home-preview.is-expanded .preview-expand:hover {
    border-color: var(--brand);
    background: var(--brand-soft);
    color: var(--brand-strong);
}

.home-preview.is-expanded .preview-expand-icon-open {
    display: none;
}

.home-preview.is-expanded .preview-expand-icon-close {
    display: block;
}

@media (max-width: 900px) {
    .home-preview.is-expanded {
        padding: 52px 12px 12px;
    }

    .home-preview.is-expanded .preview-tools {
        top: 12px;
        right: 14px;
    }
}

@media (max-width: 980px) {
    .home-hero {
        grid-template-columns: 1fr;
        gap: 36px;
        padding-top: 38px;
    }

    .home-copy {
        padding-top: 0;
    }

    .home-title {
        font-size: clamp(4rem, 13vw, 7rem);
    }

    .home-destinations {
        grid-template-columns: repeat(2, minmax(0, 1fr));
    }

    .destination:nth-child(2n) {
        border-right: 0;
    }

    .destination:nth-child(n + 3) {
        border-top: 1px solid var(--home-rule);
    }

    .destination:nth-child(2n + 1) {
        padding-left: 0;
    }

    .destination:nth-child(2n) {
        padding-left: 22px;
    }

    .destination:nth-child(n + 3) {
        padding-top: 24px;
    }
}

@media (max-width: 720px) {
    .home-shell {
        padding-bottom: 34px;
    }

    .home-hero {
        padding: 30px 0 32px;
        gap: 28px;
    }

    .home-title {
        font-size: clamp(3.5rem, 17vw, 5.4rem);
    }

    .home-kicker::after {
        display: none;
    }

    .home-lead {
        font-size: 1rem;
    }

    .home-actions .button {
        flex: 1 1 auto;
    }

    .home-destinations {
        grid-template-columns: 1fr;
    }

    .destination,
    .destination + .destination,
    .destination:nth-child(2n) {
        min-height: 0;
        padding: 20px 0;
        border-right: 0;
        border-top: 1px solid var(--home-rule);
    }

    .destination:first-child {
        border-top: 0;
    }

    .destination:nth-child(n + 3) {
        padding-top: 20px;
    }
}
</style>
