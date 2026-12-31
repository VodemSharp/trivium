<script setup lang="ts">
import { onBeforeUnmount, onMounted, shallowRef } from "vue";
import previewSnippetSource from "../../snippets/Preview/ProductPreviewSnippet.cs?raw";
import { extractPreviewRegion, highlightPreviewCode } from "~/lib/previewCode";
import { initProductPreview } from "~/lib/productPreview";

const root = shallowRef<HTMLElement | null>(null);
const withBase = useWithBase();
const cardDefinitions = [
    { key: "start", step: "01", label: "StartAsync", ariaLabel: "C# command handler for /start" },
    { key: "choose", step: "02", label: "ChoosePassAsync", ariaLabel: "C# callback handler for choosing a pass" },
    { key: "widget", step: "03", label: "SendWidget", ariaLabel: "C# Telegram HTML widget example" },
    { key: "invoice", step: "04", label: "SendInvoice", ariaLabel: "C# Stars invoice handler" },
    { key: "precheckout", step: "05", label: "ApprovePreCheckout", ariaLabel: "C# pre-checkout handler" },
] as const;
const cards = cardDefinitions.map((card) => ({
    ...card,
    html: highlightPreviewCode(
        extractPreviewRegion(previewSnippetSource, "ProductPreviewSnippet.cs", card.key),
    ),
}));
let cleanup: (() => void) | undefined;

onMounted(() => {
    if (root.value !== null) {
        cleanup = initProductPreview(root.value);
    }
});

onBeforeUnmount(() => {
    cleanup?.();
    cleanup = undefined;
});
</script>

<template>
    <section
        ref="root"
        id="pass-shop-preview"
        class="product-preview"
        aria-label="Animated sample of a Trivium Pass checkout bot"
        data-preview-root
    >
        <svg class="tg-wallpaper" aria-hidden="true">
            <defs>
                <pattern id="tg-doodles" width="104" height="104" patternUnits="userSpaceOnUse">
                    <g
                        fill="none"
                        stroke="currentColor"
                        stroke-width="0.9"
                        stroke-linecap="round"
                        stroke-linejoin="round"
                    >
                        <path d="M10 20 31 11l-5 19-5-7-11-3Z"></path>
                        <path d="m21 23 8-4"></path>
                        <path d="m68 10 2.3 4.5 4.9.7-3.6 3.5.9 4.9-4.5-2.4-4.5 2.4.9-4.9-3.6-3.5 4.9-.7L68 10Z"></path>
                        <circle cx="88" cy="46" r="5"></circle>
                        <path d="M88 37v4M88 51v4M79 46h4M93 46h4"></path>
                        <path d="M15 57h21a4 4 0 0 1 4 4v9a4 4 0 0 1-4 4H25l-7 6v-6h-3a4 4 0 0 1-4-4v-9a4 4 0 0 1 4-4Z"></path>
                        <path d="M22 68h4M30 68h2"></path>
                        <path d="M65 85c-7-4-10-8-10-12a4.5 4.5 0 0 1 8-2.5A4.5 4.5 0 0 1 71 73c0 4-3 8-10 12Z"></path>
                        <path d="M90 74v14M84 81h12"></path>
                        <circle cx="53" cy="36" r="1.5"></circle>
                        <circle cx="44" cy="92" r="1.5"></circle>
                        <path d="M48 52c4-4 8-4 12 0s8 4 12 0"></path>
                    </g>
                </pattern>
            </defs>
            <rect width="100%" height="100%" fill="url(#tg-doodles)" />
        </svg>

        <div class="preview-chat" data-preview-chat>
            <div class="tg-thread" data-thread tabindex="0" role="region" aria-label="Sample chat history">
                <div
                    class="tg-messages"
                    data-preview-messages
                    role="group"
                    aria-label="Sample Telegram chat with a Trivium Pass checkout bot"
                >
                    <div class="tg-row tg-row-out" data-row-start>
                        <div class="tg-bubble tg-bubble-out">
                            <span class="tg-text">/start</span>
                            <span class="tg-stamp">
                                14:02
                                <svg class="tg-ticks" viewBox="0 2 24 15" aria-hidden="true">
                                    <path d="M2.2 10 6.4 14.3 14.6 3.8M10.4 12.8 13.1 15.5 20.8 4.4"></path>
                                </svg>
                            </span>
                        </div>
                    </div>

                    <div class="tg-row tg-row-in" data-row="welcome">
                        <div class="tg-bubble tg-bubble-in tg-photo-bubble">
                            <img
                                class="tg-photo"
                                :src="withBase('/preview/pass-shop-welcome.webp')"
                                alt="Illustrative flat lay of Day, Week and Month Trivium Pass cards on a paper desk"
                                width="960"
                                height="600"
                                decoding="async"
                            />
                            <div class="tg-photo-caption">
                                <span class="tg-text"><strong>Trivium Pass</strong><br />Day, week and month passes.</span>
                                <span class="tg-stamp">14:02</span>
                            </div>
                        </div>
                        <div class="tg-keyboard" data-keyboard="passes" role="group" aria-label="Pass keyboard">
                            <div class="tg-key-row">
                                <span class="tg-key" data-key="item-day">Day Pass · 5 Stars</span>
                            </div>
                            <div class="tg-key-row">
                                <span class="tg-key" data-key="item-week">Week Pass · 12 Stars</span>
                            </div>
                            <div class="tg-key-row">
                                <span class="tg-key" data-key="item-month">Month Pass · 25 Stars</span>
                            </div>
                        </div>
                    </div>

                    <div class="tg-row tg-row-in" data-row="widget" hidden>
                        <div class="tg-bubble tg-bubble-in tg-widget-bubble">
                            <div class="tg-widget tg-calendar" data-widget data-widget-state="idle">
                                <div class="tg-widget-head">
                                    <span class="tg-widget-title">Start date</span>
                                    <span class="tg-widget-place">Trivium Pass</span>
                                </div>
                                <div class="tg-calendar-bar" aria-hidden="true">
                                    <span class="tg-calendar-nav">‹</span>
                                    <span class="tg-calendar-month">December 2026</span>
                                    <span class="tg-calendar-nav">›</span>
                                </div>
                                <div class="tg-calendar-week" aria-hidden="true">
                                    <span>Mo</span><span>Tu</span><span>We</span><span>Th</span><span>Fr</span><span>Sa</span><span>Su</span>
                                </div>
                                <div class="tg-calendar-grid" role="group" aria-label="December 2026 start dates">
                                    <span class="tg-calendar-day is-empty" aria-hidden="true"></span>
                                    <span class="tg-calendar-day is-past">1</span>
                                    <span class="tg-calendar-day is-past">2</span>
                                    <span class="tg-calendar-day is-past">3</span>
                                    <span class="tg-calendar-day is-past">4</span>
                                    <span class="tg-calendar-day is-past">5</span>
                                    <span class="tg-calendar-day is-past">6</span>
                                    <span class="tg-calendar-day is-past">7</span>
                                    <span class="tg-calendar-day is-past">8</span>
                                    <span class="tg-calendar-day is-past">9</span>
                                    <span class="tg-calendar-day is-past">10</span>
                                    <span class="tg-calendar-day is-past">11</span>
                                    <span class="tg-calendar-day is-past">12</span>
                                    <span class="tg-calendar-day is-past">13</span>
                                    <span class="tg-calendar-day is-past">14</span>
                                    <span class="tg-calendar-day is-past">15</span>
                                    <span class="tg-calendar-day is-past">16</span>
                                    <span class="tg-calendar-day is-past">17</span>
                                    <span class="tg-calendar-day is-past">18</span>
                                    <span class="tg-calendar-day is-past">19</span>
                                    <span class="tg-calendar-day is-past">20</span>
                                    <span class="tg-calendar-day is-today">21</span>
                                    <span class="tg-calendar-day">22</span>
                                    <span class="tg-calendar-day">23</span>
                                    <span class="tg-calendar-day" data-key="cal-24">24</span>
                                    <span class="tg-calendar-day">25</span>
                                    <span class="tg-calendar-day">26</span>
                                    <span class="tg-calendar-day">27</span>
                                    <span class="tg-calendar-day">28</span>
                                    <span class="tg-calendar-day">29</span>
                                    <span class="tg-calendar-day">30</span>
                                    <span class="tg-calendar-day">31</span>
                                </div>
                                <span class="tg-widget-confirm" data-key="widget-confirm">
                                    <span class="tg-widget-confirm-label" data-widget-confirm-label>Confirm start date</span>
                                    <span class="tg-widget-confirm-done">24 Dec confirmed ✓</span>
                                </span>
                            </div>
                            <div class="tg-widget-caption">
                                <span class="tg-text tg-widget-lead">Week Pass selected.<br />When should the pass start?</span>
                                <span class="tg-stamp">14:03</span>
                            </div>
                        </div>
                    </div>

                    <div class="tg-row tg-row-in" data-row="invoice" hidden>
                        <div class="tg-bubble tg-bubble-in tg-invoice-bubble">
                            <div class="tg-invoice" data-invoice>
                                <strong class="tg-invoice-title">Trivium Pass #4821</strong>
                                <span class="tg-invoice-desc">Week Pass · Starts 24 Dec</span>
                                <div class="tg-invoice-price-row">
                                    <span class="tg-invoice-price">
                                        <span>⭐ 12</span>
                                        <span class="tg-invoice-tag" data-invoice-tag>Test invoice</span>
                                    </span>
                                    <span class="tg-stamp">14:04</span>
                                </div>
                            </div>
                        </div>
                        <div class="tg-keyboard tg-invoice-pay" data-keyboard="pay" role="group" aria-label="Pay keyboard">
                            <div class="tg-key-row">
                                <span class="tg-key tg-pay-key" data-key="pay">
                                    <span data-pay-label>Pay ⭐ 12</span>
                                </span>
                            </div>
                        </div>
                    </div>

                    <div class="tg-row tg-row-in" data-row="paid" hidden>
                        <div class="tg-bubble tg-bubble-in tg-photo-bubble">
                            <img
                                class="tg-photo"
                                :src="withBase('/preview/pass-shop-week.webp')"
                                alt="Week Pass card for Trivium Pass #4821"
                                width="960"
                                height="600"
                                decoding="async"
                            />
                            <div class="tg-photo-caption">
                                <span class="tg-text">✅ Trivium Pass #4821 is ready!<br /><br />🎫 Week Pass · starts 24 Dec<br />🔑 Your pass code: TRIVIUM-4821</span>
                                <span class="tg-stamp">14:05</span>
                            </div>
                        </div>
                    </div>
                </div>

                <div class="tg-typing" data-preview-typing aria-hidden="true" hidden>
                    <span></span><span></span><span></span>
                </div>
            </div>

            <button
                type="button"
                class="preview-latest"
                data-preview-latest
                hidden
            >
                Latest ↓
            </button>

            <button
                type="button"
                class="preview-play"
                data-preview-play
                aria-label="Pause demo"
                title="Pause demo"
            >
                <svg class="preview-play-icon preview-play-icon-pause" viewBox="0 0 20 20" aria-hidden="true">
                    <rect x="4" y="3" width="4.2" height="14" rx="1"></rect>
                    <rect x="11.8" y="3" width="4.2" height="14" rx="1"></rect>
                </svg>
                <svg class="preview-play-icon preview-play-icon-play" viewBox="0 0 20 20" aria-hidden="true">
                    <path d="M5.2 3.1 16.4 10 5.2 16.9Z"></path>
                </svg>
            </button>
        </div>

        <div class="preview-code-rail" data-code-rail role="group" aria-label="Handler code examples">
            <article
                v-for="card in cards"
                :key="card.key"
                class="code-card"
                :class="{ 'is-active': card.key === 'start' }"
                :data-code-card="card.key"
            >
                <div class="code-card-head">
                    <span class="code-card-label"><span class="code-card-step">{{ card.step }}</span>{{ card.label }}</span>
                    <button
                        type="button"
                        class="code-copy"
                        title="Copy code"
                        data-copy-code
                        :aria-label="`Copy ${card.label} code`"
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
                        <span class="visually-hidden" aria-live="polite" data-copy-label>Copy</span>
                    </button>
                </div>
                <pre
                    class="code-card-code"
                    role="group"
                    :aria-label="card.ariaLabel"
                    v-html="card.html"
                ></pre>
            </article>
        </div>

        <div
            class="preview-progress"
            data-preview-progress-track
            role="slider"
            tabindex="0"
            aria-label="Preview playback progress"
            aria-valuemin="0"
            aria-valuemax="100"
            aria-valuenow="0"
            title="Drag to seek"
        >
            <span class="preview-progress-fill" data-preview-progress></span>
            <span class="preview-progress-thumb" data-preview-progress-thumb aria-hidden="true"></span>
        </div>
    </section>
</template>

<style scoped>
/* Product preview */

.product-preview {
    position: relative;
    display: grid;
    grid-template-columns: minmax(0, 1fr) 312px;
    height: 500px;
    overflow: hidden;
    border: 1px solid color-mix(in srgb, var(--ink) 46%, transparent);
    border-radius: 12px;
    background: var(--tg-chat);
    box-shadow: var(--shadow);
}

.tg-wallpaper {
    position: absolute;
    inset: 0;
    z-index: 0;
    width: 100%;
    height: 100%;
    color: var(--tg-pattern);
    pointer-events: none;
}

.preview-chat {
    position: relative;
    z-index: 1;
    min-width: 0;
    min-height: 0;
    height: 100%;
    cursor: pointer;
}

.preview-chat::before {
    content: "";
    position: absolute;
    top: 0;
    right: 0;
    left: 0;
    z-index: 6;
    height: 18px;
    background: linear-gradient(
        to bottom,
        var(--tg-chat) 18%,
        color-mix(in srgb, var(--tg-chat) 68%, transparent) 70%,
        transparent 100%
    );
    pointer-events: none;
}

.preview-chat::after {
    content: "";
    position: absolute;
    inset: 0;
    z-index: 7;
    background: var(--tg-scrim);
    opacity: 0;
    pointer-events: none;
    -webkit-backdrop-filter: blur(0) saturate(0.92);
    backdrop-filter: blur(0) saturate(0.92);
    transition:
        opacity 190ms ease,
        -webkit-backdrop-filter 190ms ease,
        backdrop-filter 190ms ease;
}

.preview-chat:hover::after,
.preview-chat:has(:focus-visible)::after {
    opacity: 1;
    -webkit-backdrop-filter: blur(2.5px) saturate(0.92);
    backdrop-filter: blur(2.5px) saturate(0.92);
}

.tg-thread {
    position: relative;
    z-index: 1;
    height: 100%;
    overflow-x: hidden;
    overflow-y: auto;
    padding: 12px 10px 28px 12px;
    outline-offset: -3px;
    scrollbar-color: var(--tg-scroll-thumb) transparent;
    scrollbar-width: thin;
}

.tg-thread::-webkit-scrollbar {
    width: 6px;
}

.tg-thread::-webkit-scrollbar-thumb {
    border-radius: 999px;
    background: var(--tg-scroll-thumb);
}

.tg-messages {
    position: relative;
    z-index: 1;
    display: flex;
    flex-direction: column;
    align-items: flex-start;
    gap: 8px;
}

.tg-row {
    display: flex;
    flex-direction: column;
    gap: 3px;
}

.tg-row-out {
    align-self: flex-end;
    align-items: flex-end;
    max-width: 82%;
}

.tg-row-in {
    align-self: flex-start;
    align-items: flex-start;
    width: 100%;
    max-width: 340px;
}

.tg-bubble {
    display: flex;
    flex-wrap: wrap;
    align-items: flex-end;
    gap: 1px 7px;
    max-width: 100%;
    padding: 6px 9px 5px;
    border-radius: 12px;
    box-shadow: var(--tg-shadow);
    font-size: 0.78rem;
    line-height: 1.4;
}

.tg-bubble-out {
    border-bottom-right-radius: 3px;
    background: var(--tg-bubble-out);
    color: var(--tg-bubble-out-ink);
}

.tg-bubble-in {
    border-bottom-left-radius: 3px;
    background: var(--tg-bubble-in);
    color: var(--tg-bubble-in-ink);
}

.tg-text {
    min-width: 0;
    white-space: pre-line;
}

.tg-stamp {
    display: inline-flex;
    align-items: center;
    gap: 4px;
    margin-left: auto;
    padding-top: 2px;
    color: var(--tg-stamp-in);
    font-family: var(--font-sans);
    font-size: 0.6rem;
    line-height: 1;
    white-space: nowrap;
}

.tg-bubble-out .tg-stamp {
    color: var(--tg-stamp-out);
}

.tg-ticks {
    width: 16px;
    height: 10px;
    fill: none;
    stroke: var(--tg-ticks);
    stroke-width: 2.1;
    stroke-linecap: round;
    stroke-linejoin: round;
    transition:
        opacity 160ms ease,
        transform 160ms ease;
}

.tg-bubble-out.ticks-pending .tg-ticks {
    opacity: 0.28;
    transform: scale(0.88);
}

.tg-photo-bubble {
    display: flex;
    flex-direction: column;
    align-items: stretch;
    gap: 3px;
    width: 100%;
    padding: 0 0 5px;
    overflow: hidden;
}

.tg-photo {
    display: block;
    width: 100%;
    height: auto;
    aspect-ratio: 16 / 10;
    border-radius: 0;
    background: var(--tg-key-bg);
    object-fit: cover;
}

.tg-photo-caption {
    display: flex;
    flex-wrap: nowrap;
    align-items: flex-end;
    gap: 1px 7px;
    padding: 0 9px 2px;
}

.tg-photo-caption .tg-text {
    flex: 1 1 auto;
    min-width: 0;
}

.tg-widget-bubble,
.tg-invoice-bubble {
    width: 100%;
}

.tg-widget-bubble {
    display: flex;
    flex-direction: column;
    align-items: stretch;
    gap: 6px;
    padding: 5px;
}

.tg-widget-caption {
    display: flex;
    align-items: flex-end;
    gap: 8px;
    width: 100%;
    padding: 0 4px 1px;
}

.tg-widget-lead {
    flex: 1 1 auto;
    display: block;
    padding: 0;
}

.tg-widget-caption .tg-stamp {
    margin-left: auto;
    padding-top: 0;
}

.tg-widget {
    display: flex;
    flex-direction: column;
    gap: 8px;
    padding: 4px 5px 2px;
    color: var(--tg-bubble-in-ink);
}

.tg-widget-head {
    display: flex;
    align-items: baseline;
    justify-content: space-between;
    gap: 8px;
}

.tg-widget-title {
    font-size: 0.72rem;
    font-weight: 700;
    line-height: 1.2;
}

.tg-widget-place {
    color: var(--tg-stamp-in);
    font-family: var(--font-sans);
    font-size: 0.52rem;
    font-weight: 700;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    white-space: nowrap;
}

.tg-widget.tg-calendar {
    gap: 5px;
    padding: 4px 5px 2px;
}

.tg-calendar-bar {
    display: flex;
    align-items: center;
    justify-content: center;
    gap: 12px;
}

.tg-calendar-month {
    min-width: 104px;
    color: var(--tg-bubble-in-ink);
    font-family: var(--font-sans);
    font-size: 0.72rem;
    font-weight: 700;
    text-align: center;
}

.tg-calendar-nav {
    display: grid;
    place-items: center;
    width: 24px;
    height: 24px;
    border: 0;
    border-radius: 999px;
    background: transparent;
    color: var(--tg-stamp-in);
    font-family: var(--font-sans);
    font-size: 1rem;
    line-height: 1;
    user-select: none;
}

.tg-calendar-week,
.tg-calendar-grid {
    display: grid;
    grid-template-columns: repeat(7, minmax(0, 1fr));
    gap: 3px;
    text-align: center;
}

.tg-calendar-week {
    color: var(--tg-stamp-in);
    font-family: var(--font-sans);
    font-size: 0.5rem;
    font-weight: 700;
    letter-spacing: 0.04em;
    line-height: 1.2;
    text-transform: uppercase;
}

.tg-calendar-day {
    display: grid;
    place-items: center;
    height: 24px;
    border: 1px solid transparent;
    border-radius: 7px;
    color: var(--tg-bubble-in-ink);
    font-family: var(--font-sans);
    font-size: 0.64rem;
    font-weight: 600;
    line-height: 1;
    user-select: none;
    transition:
        background-color 120ms ease,
        border-color 120ms ease,
        color 120ms ease,
        transform 90ms ease;
}

.tg-calendar-day.is-muted {
    color: var(--tg-stamp-in);
    opacity: 0.35;
}

.tg-calendar-day.is-past {
    color: var(--tg-stamp-in);
    opacity: 0.42;
}

.tg-calendar-day.is-empty {
    pointer-events: none;
}

.tg-calendar-day.is-today {
    border-color: color-mix(in srgb, var(--tg-bubble-in-ink) 55%, transparent);
}

.tg-calendar-day.is-pressed {
    background: var(--tg-key-hover);
    transform: scale(0.92);
}

.tg-calendar-day.is-selected {
    border-color: var(--tg-action);
    background: var(--tg-action);
    color: var(--tg-action-contrast);
    opacity: 1;
}

.tg-widget[data-widget-state="confirmed"] .tg-calendar-day:not(.is-selected) {
    opacity: 0.38;
}

.tg-widget-confirm {
    display: flex;
    align-items: center;
    justify-content: center;
    min-height: 30px;
    padding: 6px 9px;
    border: 1px solid var(--tg-key-line);
    border-radius: 8px;
    background: var(--tg-key-bg);
    color: var(--tg-bubble-in-ink);
    font-family: var(--font-sans);
    font-size: 0.72rem;
    font-weight: 600;
    line-height: 1.2;
    text-align: center;
    user-select: none;
    transition:
        background-color 120ms ease,
        border-color 120ms ease,
        color 120ms ease,
        transform 90ms ease;
}

.tg-widget[data-widget-state="idle"] .tg-widget-confirm {
    color: var(--tg-stamp-in);
}

.tg-widget-confirm.is-pressed {
    background: var(--tg-key-hover);
    transform: scale(0.985);
}

.tg-widget-confirm-done {
    display: none;
}

.tg-widget[data-widget-state="confirmed"] .tg-widget-confirm-label {
    display: none;
}

.tg-widget[data-widget-state="confirmed"] .tg-widget-confirm-done {
    display: inline;
}

.tg-widget[data-widget-state="confirmed"] .tg-widget-confirm {
    border-color: var(--tg-action);
    background: transparent;
    color: var(--tg-action);
}

.tg-invoice {
    display: flex;
    flex-direction: column;
    gap: 2px;
    width: 100%;
    color: var(--tg-bubble-in-ink);
}

.tg-invoice-title {
    color: var(--tg-accent);
    font-size: 0.8rem;
    font-weight: 700;
    line-height: 1.3;
}

.tg-invoice-desc {
    font-size: 0.76rem;
    line-height: 1.35;
}

.tg-invoice-price-row {
    display: flex;
    align-items: baseline;
    justify-content: space-between;
    gap: 10px;
    margin-top: 2px;
    font-size: 0.76rem;
    line-height: 1.35;
}

.tg-invoice-price {
    display: inline-flex;
    align-items: baseline;
    gap: 5px;
    font-weight: 600;
}

.tg-invoice-tag {
    display: inline;
    color: var(--tg-stamp-in);
    font-family: var(--font-mono);
    font-size: 0.55rem;
    font-weight: 700;
    letter-spacing: 0.03em;
    text-transform: uppercase;
}

.tg-invoice.is-paid .tg-invoice-tag {
    display: inline;
    color: var(--brand-strong);
}

.tg-invoice-price-row .tg-stamp {
    margin-left: auto;
    padding-top: 0;
}

.tg-invoice-pay {
    width: 100%;
    margin-top: 0;
}

.tg-invoice-pay .tg-key {
    position: relative;
    padding: 9px 22px;
}

.tg-pay-key::after {
    content: "";
    position: absolute;
    top: 5px;
    right: 6px;
    width: 14px;
    height: 10px;
    border: 1.5px solid currentColor;
    border-radius: 2px;
    background: linear-gradient(
        to bottom,
        transparent 1.5px,
        currentColor 1.5px,
        currentColor 3px,
        transparent 3px
    );
    opacity: 0.85;
}

.tg-pay-key.is-processing {
    opacity: 0.68;
}

.tg-typing {
    position: relative;
    z-index: 1;
    display: inline-flex;
    align-items: center;
    align-self: flex-start;
    gap: 4px;
    margin-top: 9px;
    padding: 9px 11px;
    border-radius: 10px 10px 10px 3px;
    background: var(--tg-bubble-in);
    box-shadow: var(--tg-shadow);
}

.tg-typing span {
    width: 5px;
    height: 5px;
    border-radius: 50%;
    background: var(--tg-stamp-in);
    animation: tg-typing-dot 900ms ease-in-out infinite;
}

.tg-typing span:nth-child(2) {
    animation-delay: 120ms;
}

.tg-typing span:nth-child(3) {
    animation-delay: 240ms;
}

.product-preview.is-paused .tg-typing span {
    animation-play-state: paused;
}

.tg-keyboard {
    display: flex;
    flex-direction: column;
    gap: 4px;
    width: 100%;
    margin-top: 3px;
}

.tg-key-row {
    display: flex;
    overflow: hidden;
    border-radius: 10px;
    background: var(--tg-key-bg);
    box-shadow: var(--tg-shadow);
}

.tg-key {
    display: block;
    flex: 1 1 0;
    min-width: 0;
    padding: 8px 6px;
    border-right: 0;
    color: var(--tg-bubble-in-ink);
    font-family: var(--font-sans);
    font-size: 0.75rem;
    font-weight: 600;
    line-height: 1.2;
    text-align: center;
    user-select: none;
    transition:
        background-color 110ms ease,
        opacity 140ms ease,
        transform 90ms ease;
}

.tg-key:last-child {
    border-right: 0;
}

.tg-key.is-pressed {
    background: var(--tg-key-hover);
    transform: scale(0.97);
}

.preview-latest {
    position: absolute;
    bottom: 46px;
    left: 50%;
    z-index: 9;
    padding: 4px 9px;
    border: 1px solid rgba(255, 255, 255, 0.14);
    border-radius: 999px;
    background: var(--tg-overlay-bg);
    box-shadow: 0 4px 12px rgba(0, 0, 0, 0.26);
    color: var(--tg-overlay-ink);
    font-family: var(--font-mono);
    font-size: 0.56rem;
    font-weight: 700;
    letter-spacing: 0.05em;
    line-height: 1.2;
    text-transform: uppercase;
    cursor: pointer;
    transform: translateX(-50%);
}

.preview-progress {
    position: absolute;
    right: 0;
    bottom: 0;
    left: 0;
    z-index: 12;
    height: 16px;
    outline: none;
    cursor: pointer;
    touch-action: none;
    user-select: none;
    -webkit-user-select: none;
}

.preview-progress::before {
    content: "";
    position: absolute;
    right: 0;
    bottom: 5px;
    left: 0;
    height: 2px;
    background: color-mix(in srgb, var(--tg-border) 70%, transparent);
    pointer-events: none;
}

.preview-progress-fill {
    position: absolute;
    bottom: 5px;
    left: 0;
    display: block;
    width: 100%;
    height: 2px;
    background: var(--brand);
    transform: scaleX(0);
    transform-origin: left center;
    pointer-events: none;
}

.preview-progress-thumb {
    position: absolute;
    bottom: 1px;
    left: 0;
    width: 10px;
    height: 10px;
    border: 1.5px solid var(--bg-elevated);
    border-radius: 50%;
    background: var(--brand);
    box-shadow: 0 1px 3px rgba(11, 24, 43, 0.3);
    pointer-events: none;
    opacity: 0.72;
    transform: translateX(-50%) scale(0.82);
    transition:
        opacity 120ms ease,
        box-shadow 120ms ease,
        transform 140ms ease;
}

.preview-progress:hover .preview-progress-thumb,
.preview-progress:focus-visible .preview-progress-thumb,
.product-preview.is-scrubbing .preview-progress-thumb {
    opacity: 1;
    transform: translateX(-50%) scale(1);
}

.preview-progress:focus-visible .preview-progress-thumb {
    box-shadow:
        0 0 0 3px color-mix(in srgb, var(--brand) 28%, transparent),
        0 1px 3px rgba(11, 24, 43, 0.3);
}

.product-preview.is-scrubbing .preview-progress {
    cursor: grabbing;
}

.preview-play {
    position: absolute;
    top: 50%;
    left: 50%;
    z-index: 10;
    display: grid;
    place-items: center;
    width: 64px;
    height: 64px;
    padding: 0;
    border: 1px solid rgba(255, 255, 255, 0.24);
    border-radius: 50%;
    background: color-mix(in srgb, var(--tg-overlay-bg) 76%, transparent);
    box-shadow:
        0 16px 36px rgba(0, 0, 0, 0.46),
        inset 0 1px 0 rgba(255, 255, 255, 0.14);
    color: var(--tg-overlay-ink);
    cursor: pointer;
    opacity: 0;
    pointer-events: none;
    transform: translate(-50%, -50%) scale(0.92);
    -webkit-backdrop-filter: blur(14px) saturate(0.85);
    backdrop-filter: blur(14px) saturate(0.85);
    transition:
        background-color 140ms ease,
        opacity 160ms ease,
        transform 180ms cubic-bezier(0.16, 1, 0.3, 1);
}

.preview-chat:hover .preview-play,
.preview-chat:has(:focus-visible) .preview-play {
    opacity: 1;
    pointer-events: auto;
    transform: translate(-50%, -50%) scale(1);
}

@media (hover: none) {
    .product-preview.is-paused .preview-play {
        opacity: 1;
        pointer-events: auto;
        transform: translate(-50%, -50%) scale(1);
    }
}

.preview-play:hover {
    background: color-mix(in srgb, var(--tg-overlay-bg) 92%, transparent);
}

.preview-play:focus-visible {
    outline: 2px solid var(--tg-overlay-ink);
    outline-offset: 3px;
}

.preview-play-icon {
    width: 22px;
    height: 22px;
    fill: currentColor;
}

.preview-play-icon-play {
    display: none;
    margin-left: 2px;
}

.product-preview.is-paused .preview-play-icon-pause {
    display: none;
}

.product-preview.is-paused .preview-play-icon-play {
    display: block;
}

.preview-code-rail {
    position: relative;
    z-index: 2;
    display: flex;
    flex-direction: column;
    gap: 10px;
    min-width: 0;
    min-height: 0;
    height: 100%;
    padding: 42px 10px 14px 0;
    overflow-x: hidden;
    overflow-y: auto;
    scrollbar-color: var(--code-scroll-thumb) transparent;
    scrollbar-width: thin;
    -webkit-mask-image: linear-gradient(to bottom, transparent 0, #000 42px);
    mask-image: linear-gradient(to bottom, transparent 0, #000 42px);
}

.preview-code-rail::-webkit-scrollbar {
    width: 6px;
    height: 6px;
}

.preview-code-rail::-webkit-scrollbar-thumb {
    border-radius: 999px;
    background: var(--code-scroll-thumb);
}

.code-card {
    flex: none;
    padding: 8px 10px 11px;
    border: 1px solid color-mix(in srgb, var(--code-method) 26%, var(--code-surface-line));
    border-radius: 7px;
    background: var(--code-surface);
    box-shadow: var(--code-slip-shadow);
    color: var(--code-ink);
    user-select: none;
    -webkit-user-select: none;
    transform: translateX(2px);
    transition:
        border-color 180ms ease,
        transform 200ms cubic-bezier(0.16, 1, 0.3, 1);
}

.code-card.is-active {
    border-color: color-mix(in srgb, var(--code-method) 58%, var(--code-surface-line));
    transform: translateX(0);
}

.code-card-head {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 8px;
    min-width: 0;
    margin-bottom: 6px;
}

.code-card-label {
    display: inline-flex;
    align-items: center;
    gap: 6px;
    min-width: 0;
    overflow: hidden;
    color: var(--code-muted);
    font-family: var(--font-mono);
    font-size: 0.55rem;
    font-weight: 700;
    letter-spacing: 0.04em;
    line-height: 1.2;
    text-overflow: ellipsis;
    white-space: nowrap;
    opacity: 0.72;
    transition: opacity 180ms ease;
}

.code-card-step {
    color: var(--code-method);
}

.code-copy {
    display: inline-flex;
    flex: none;
    align-items: center;
    justify-content: center;
    width: 22px;
    height: 22px;
    padding: 0;
    border: 1px solid var(--code-surface-line);
    border-radius: 4px;
    background: transparent;
    color: var(--code-muted);
    cursor: pointer;
    opacity: 0.78;
    transition:
        background-color 120ms ease,
        border-color 120ms ease,
        color 120ms ease,
        opacity 120ms ease;
}

.code-copy svg {
    flex: none;
    width: 12px;
    height: 12px;
    fill: none;
    stroke: currentColor;
    stroke-linecap: round;
    stroke-linejoin: round;
    stroke-width: 1.3;
}

.code-copy:hover {
    border-color: color-mix(in srgb, var(--code-method) 48%, var(--code-surface-line));
    color: var(--code-ink);
    opacity: 1;
}

.code-copy:focus-visible {
    outline: 2px solid color-mix(in srgb, var(--code-method) 70%, transparent);
    outline-offset: 1px;
    color: var(--code-ink);
    opacity: 1;
}

.code-copy.is-copied,
.code-card.is-active .code-copy {
    opacity: 1;
}

.code-copy.is-copied {
    border-color: color-mix(in srgb, var(--code-method) 55%, var(--code-surface-line));
    color: var(--code-method);
}

.code-copy.is-copy-failed {
    border-color: color-mix(in srgb, var(--signal) 55%, var(--code-surface-line));
    color: var(--signal);
}

.code-card-code {
    margin: 0;
    padding: 0;
    overflow: hidden;
    background: transparent;
    color: var(--code-ink);
    font-family: var(--font-mono);
    font-size: 0.57rem;
    line-height: 1.5;
    white-space: pre;
    tab-size: 4;
    opacity: 0.72;
    user-select: none;
    -webkit-user-select: none;
    transition: opacity 180ms ease;
}

.code-card.is-active .code-card-code,
.code-card.is-active .code-card-label,
.code-card:hover .code-card-code,
.code-card:hover .code-card-label,
.code-card:focus-within .code-card-code,
.code-card:focus-within .code-card-label {
    opacity: 1;
}

.code-card-code :deep(.c-attr) {
    color: var(--code-attr);
}

.code-card-code :deep(.c-kw) {
    color: var(--code-keyword);
}

.code-card-code :deep(.c-type) {
    color: var(--code-type);
}

.code-card-code :deep(.c-method) {
    color: var(--code-method);
}

.code-card-code :deep(.c-field) {
    color: var(--code-field);
}

.code-card-code :deep(.c-str) {
    color: var(--code-string);
}

.code-card-code :deep(.c-interp) {
    color: var(--code-interp);
}

.code-card-code :deep(.c-num) {
    color: var(--code-number);
}

.code-card-code :deep(.c-comment) {
    color: var(--code-muted);
}

@keyframes tg-rise {
    from {
        opacity: 0;
        transform: translateY(5px);
    }

    to {
        opacity: 1;
        transform: translateY(0);
    }
}

@keyframes tg-fade {
    from {
        opacity: 0.45;
    }

    to {
        opacity: 1;
    }
}

@keyframes tg-slide-next {
    from {
        opacity: 0;
        transform: translateX(8px);
    }

    to {
        opacity: 1;
        transform: translateX(0);
    }
}

@keyframes tg-slide-prev {
    from {
        opacity: 0;
        transform: translateX(-8px);
    }

    to {
        opacity: 1;
        transform: translateX(0);
    }
}

@keyframes tg-typing-dot {
    0%,
    60%,
    100% {
        opacity: 0.35;
        transform: translateY(0);
    }

    30% {
        opacity: 1;
        transform: translateY(-2px);
    }
}

.tg-messages.is-playing .tg-row-out .tg-bubble {
    animation: tg-rise 180ms cubic-bezier(0.16, 1, 0.3, 1) both;
}

.tg-row.is-revealing .tg-bubble {
    animation: tg-rise 200ms cubic-bezier(0.16, 1, 0.3, 1) both;
}

.tg-row.is-revealing .tg-keyboard {
    animation: tg-rise 200ms cubic-bezier(0.16, 1, 0.3, 1) 60ms both;
}

.tg-row.is-snapping-out {
    overflow: hidden;
}

.tg-row.is-snapping-out .tg-bubble,
.tg-row.is-snapping-out .tg-keyboard {
    visibility: hidden;
    pointer-events: none;
}

.product-preview :deep(.tg-snap-canvas) {
    position: absolute;
    z-index: 6;
    pointer-events: none;
}

.tg-text.is-updating {
    animation: tg-fade 180ms ease both;
}

.tg-text.slide-next {
    animation: tg-slide-next 180ms cubic-bezier(0.16, 1, 0.3, 1) both;
}

.tg-text.slide-prev {
    animation: tg-slide-prev 180ms cubic-bezier(0.16, 1, 0.3, 1) both;
}

@media (max-width: 720px), (min-width: 981px) and (max-width: 1180px) {
    .product-preview {
        grid-template-columns: minmax(0, 1fr);
        grid-template-rows: 400px auto;
        height: auto;
    }

    .preview-chat {
        height: 400px;
    }

    .preview-chat::before {
        height: 42px;
    }

    .tg-thread {
        padding: 42px 10px 28px 12px;
    }

    .tg-row-in {
        max-width: 380px;
    }

    .preview-code-rail {
        flex-direction: row;
        align-items: stretch;
        gap: 10px;
        height: auto;
        padding: 10px 10px 12px;
        overflow-x: auto;
        overflow-y: hidden;
        border-top: 1px solid color-mix(in srgb, var(--tg-border) 55%, transparent);
        -webkit-mask-image: none;
        mask-image: none;
    }

    .preview-code-rail::-webkit-scrollbar {
        height: 6px;
    }

    .code-card {
        flex: 0 0 clamp(250px, 86%, 340px);
        min-width: 0;
    }

    .code-card:not(.is-active) .code-card-code,
    .code-card:not(.is-active) .code-card-label {
        opacity: 0.68;
    }

    .code-card-code {
        font-size: 0.54rem;
        line-height: 1.48;
    }

    .preview-play {
        width: 58px;
        height: 58px;
    }
}

/* Playback locks preview scrolling and hides Copy until paused. */

.product-preview:not(.is-paused) .tg-thread,
.product-preview:not(.is-paused) .preview-code-rail {
    overflow: hidden;
    scrollbar-width: none;
}

.product-preview:not(.is-paused) .tg-thread::-webkit-scrollbar,
.product-preview:not(.is-paused) .preview-code-rail::-webkit-scrollbar {
    display: none;
}

.product-preview:not(.is-paused) .code-copy {
    visibility: hidden;
    opacity: 0;
    pointer-events: none;
}

.product-preview:not(.is-paused) .preview-latest {
    display: none;
}
</style>

<style>
/* Expanded state wraps this component in .home-preview.is-expanded from pages/index.vue; keep these rules unscoped. */
.home-preview.is-expanded .product-preview {
    width: min(1400px, calc(100vw - 40px));
    height: min(800px, calc(100vh - 68px));
    height: min(800px, calc(100dvh - 68px));
    grid-template-columns: minmax(0, 1fr) clamp(400px, 32vw, 480px);
    grid-template-rows: minmax(0, 1fr);
    border-radius: 14px;
    box-shadow: 0 28px 70px rgba(11, 24, 43, 0.28);
}

.home-preview.is-expanded .preview-chat {
    height: 100%;
}

.home-preview.is-expanded .preview-chat::before {
    height: 18px;
}

.home-preview.is-expanded .tg-thread {
    padding: 18px max(28px, calc((100% - 720px) / 2)) 36px;
}

.home-preview.is-expanded .tg-row-in {
    max-width: 720px;
}

.home-preview.is-expanded .tg-bubble {
    padding: 8px 11px 6px;
    font-size: 0.88rem;
    line-height: 1.45;
}

.home-preview.is-expanded .tg-photo-bubble {
    padding: 0 0 6px;
}

.home-preview.is-expanded .tg-photo-caption {
    padding: 0 10px 2px;
}

.home-preview.is-expanded .tg-stamp {
    font-size: 0.68rem;
}

.home-preview.is-expanded .tg-keyboard {
    margin-top: 4px;
}

.home-preview.is-expanded .tg-key {
    padding: 9px 8px;
    font-size: 0.84rem;
}

.home-preview.is-expanded .tg-widget-bubble,
.home-preview.is-expanded .tg-invoice-bubble {
    max-width: 540px;
}

.home-preview.is-expanded .tg-widget {
    gap: 9px;
    padding: 6px;
}

.home-preview.is-expanded .tg-widget-title {
    font-size: 0.82rem;
}

.home-preview.is-expanded .tg-widget-place {
    font-size: 0.6rem;
}

.home-preview.is-expanded .tg-calendar-month {
    font-size: 0.74rem;
}

.home-preview.is-expanded .tg-calendar-week {
    font-size: 0.54rem;
}

.home-preview.is-expanded .tg-calendar-day {
    height: 27px;
    font-size: 0.7rem;
}

.home-preview.is-expanded .tg-calendar-nav {
    width: 26px;
    height: 26px;
    font-size: 1.05rem;
}

.home-preview.is-expanded .tg-widget-confirm {
    min-height: 34px;
    font-size: 0.82rem;
}

.home-preview.is-expanded .tg-invoice {
    gap: 3px;
}

.home-preview.is-expanded .tg-invoice-title {
    font-size: 0.92rem;
}

.home-preview.is-expanded .tg-invoice-desc,
.home-preview.is-expanded .tg-invoice-price-row {
    font-size: 0.84rem;
}

.home-preview.is-expanded .tg-invoice-tag {
    font-size: 0.58rem;
}

.home-preview.is-expanded .tg-invoice-pay .tg-key {
    padding: 9px 22px;
}

.home-preview.is-expanded .tg-typing {
    padding: 11px 13px;
}

.home-preview.is-expanded .preview-code-rail {
    flex-direction: column;
    align-items: stretch;
    gap: 12px;
    height: 100%;
    padding: 16px 12px 18px 4px;
    overflow-x: hidden;
    overflow-y: auto;
    border-top: 0;
    -webkit-mask-image: none;
    mask-image: none;
}

.home-preview.is-expanded .preview-code-rail::-webkit-scrollbar {
    width: 6px;
    height: 6px;
}

.home-preview.is-expanded .code-card {
    flex: none;
    padding: 10px 12px 13px;
}

.home-preview.is-expanded .code-card-head {
    margin-bottom: 8px;
}

.home-preview.is-expanded .code-card-label {
    font-size: 0.62rem;
}

.home-preview.is-expanded .code-copy {
    width: 24px;
    height: 24px;
}

.home-preview.is-expanded .code-copy svg {
    width: 13px;
    height: 13px;
}

.home-preview.is-expanded .code-card-code {
    font-size: 0.7rem;
    line-height: 1.55;
}

.home-preview.is-expanded .code-card:not(.is-active) .code-card-code,
.home-preview.is-expanded .code-card:not(.is-active) .code-card-label {
    opacity: 0.72;
}

.home-preview.is-expanded .code-card:not(.is-active):hover .code-card-code,
.home-preview.is-expanded .code-card:not(.is-active):hover .code-card-label,
.home-preview.is-expanded .code-card:not(.is-active):focus-within .code-card-code,
.home-preview.is-expanded .code-card:not(.is-active):focus-within .code-card-label {
    opacity: 1;
}

@media (max-width: 900px) {
    .home-preview.is-expanded .product-preview {
        width: 100%;
        height: calc(100vh - 64px);
        height: calc(100dvh - 64px);
        grid-template-columns: minmax(0, 1fr);
        grid-template-rows: minmax(0, 1fr) auto;
    }

    .home-preview.is-expanded .preview-chat {
        height: 100%;
        min-height: 0;
    }

    .home-preview.is-expanded .tg-thread {
        padding: 14px 12px 26px;
    }

    .home-preview.is-expanded .tg-row-in {
        max-width: 520px;
    }

    .home-preview.is-expanded .preview-code-rail {
        flex-direction: row;
        align-items: stretch;
        gap: 10px;
        height: auto;
        padding: 10px 10px 12px;
        overflow-x: auto;
        overflow-y: hidden;
        border-top: 1px solid color-mix(in srgb, var(--tg-border) 55%, transparent);
    }

    .home-preview.is-expanded .code-card {
        flex: 0 0 clamp(260px, 84vw, 360px);
        padding: 9px 11px 12px;
    }

    .home-preview.is-expanded .code-card-code {
        font-size: 0.6rem;
        line-height: 1.5;
    }
}

@media (max-width: 420px) {
    .home-preview.is-expanded .code-card-code {
        font-size: 0.56rem;
    }
}
</style>
