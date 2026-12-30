<script setup lang="ts">
const label =
    "Routing precedence from exact template match through most specific template, default route and fallback route, with an example of a parameterized command match.";
</script>

<template>
    <DiagramFrame label="How Trivium chooses a route" :aspect-ratio="860 / 356">
        <svg viewBox="0 0 860 356" role="img" aria-labelledby="routing-title routing-desc">
            <title id="routing-title">How Trivium chooses a route</title>
            <desc id="routing-desc">{{ label }}</desc>
            <defs>
                <marker
                    id="routing-arrow"
                    viewBox="0 0 10 10"
                    refX="8.5"
                    refY="5"
                    markerWidth="7"
                    markerHeight="7"
                    orient="auto-start-reverse"
                >
                    <path d="M0 0 10 5 0 10Z" class="diagram-arrow"></path>
                </marker>
            </defs>

            <text x="30" y="24" class="diagram-text">Matching precedence</text>

            <rect x="30" y="40" width="410" height="50" rx="2" class="diagram-box-accent"></rect>
            <text x="44" y="62" class="diagram-text">1. Exact template</text>
            <text x="44" y="78" class="diagram-subtext">Every segment is literal and compared</text>

            <path d="M235 90.625 V106" class="diagram-line" marker-end="url(#routing-arrow)"></path>

            <rect x="30" y="112" width="410" height="56" rx="2" class="diagram-box"></rect>
            <text x="44" y="137" class="diagram-text">2. Most specific template</text>
            <text x="44" y="154" class="diagram-subtext">More literal segments → more literal characters → more segments</text>

            <path d="M235 168.625 V184" class="diagram-line" marker-end="url(#routing-arrow)"></path>

            <rect x="30" y="190" width="410" height="50" rx="2" class="diagram-box"></rect>
            <text x="44" y="212" class="diagram-text">3. Default route for the update kind</text>
            <text x="44" y="228" class="diagram-subtext">One default per kind and bot scope</text>

            <path d="M235 240.625 V256" class="diagram-line" marker-end="url(#routing-arrow)"></path>

            <rect x="30" y="262" width="410" height="50" rx="2" class="diagram-box-warn"></rect>
            <text x="44" y="284" class="diagram-text">4. Fallback catch-all</text>
            <text x="44" y="300" class="diagram-subtext">One fallback when no template or default route matches</text>

            <rect x="490" y="40" width="340" height="272" rx="2" class="diagram-box"></rect>
            <text x="510" y="66" class="diagram-text">Example</text>
            <text x="510" y="92" class="diagram-mono">/move@MyBot north 3 now</text>

            <rect x="510" y="110" width="300" height="54" rx="2" class="diagram-box-accent"></rect>
            <text x="524" y="132" class="diagram-mono">/move &#123;direction&#125; &#123;steps&#125;</text>
            <text x="524" y="149" class="diagram-subtext">Mention normalized for this bot</text>

            <path d="M660 164.625 V188" class="diagram-line" marker-end="url(#routing-arrow)"></path>

            <text x="510" y="210" class="diagram-subtext">RouteParameters</text>
            <text x="510" y="228" class="diagram-mono">direction = north</text>
            <text x="510" y="244" class="diagram-mono">steps = 3</text>

            <text x="510" y="272" class="diagram-subtext">CommandArguments</text>
            <text x="510" y="290" class="diagram-mono">Raw = "now"</text>
        </svg>
        <template #caption>Templates capture whole segments only. The trimmed tail becomes quote-aware command arguments.</template>
    </DiagramFrame>
</template>
