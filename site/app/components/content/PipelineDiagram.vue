<script setup lang="ts">
const label =
    "Runtime pipeline: polling, webhook and in-process dispatch feed ingress filters, route matching, the per-update scope, guards, middleware, a generated handler invoker and the update error handler.";
</script>

<template>
    <DiagramFrame label="The Trivium update pipeline" :aspect-ratio="860 / 556">
        <svg viewBox="0 0 860 556" role="img" aria-labelledby="pipeline-title pipeline-desc">
            <title id="pipeline-title">The Trivium update pipeline</title>
            <desc id="pipeline-desc">{{ label }}</desc>
            <defs>
                <marker
                    id="pipeline-arrow"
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

            <rect x="20" y="14" width="250" height="44" rx="2" class="diagram-box"></rect>
            <text x="145" y="32" text-anchor="middle" class="diagram-text">Polling loop</text>
            <text x="145" y="47" text-anchor="middle" class="diagram-subtext">Background worker</text>

            <rect x="305" y="14" width="250" height="44" rx="2" class="diagram-box"></rect>
            <text x="430" y="32" text-anchor="middle" class="diagram-text">Webhook endpoint</text>
            <text x="430" y="47" text-anchor="middle" class="diagram-subtext">ASP.NET Core request</text>

            <rect x="590" y="14" width="250" height="44" rx="2" class="diagram-box"></rect>
            <text x="715" y="32" text-anchor="middle" class="diagram-text">In-process dispatch</text>
            <text x="715" y="47" text-anchor="middle" class="diagram-subtext">Tests and background work</text>

            <path d="M145 58.625 V82 M715 58.625 V82 M145 82 H715" class="diagram-line"></path>
            <path d="M430 58.625 V104.3" class="diagram-line" marker-end="url(#pipeline-arrow)"></path>

            <rect x="220" y="106" width="420" height="38" rx="2" class="diagram-box"></rect>
            <text x="430" y="122" text-anchor="middle" class="diagram-text">Ingress filters</text>
            <text x="430" y="138" text-anchor="middle" class="diagram-subtext">dedup, allowlists</text>
            <path d="M430 144.625 V163" class="diagram-line" marker-end="url(#pipeline-arrow)"></path>

            <rect x="220" y="168" width="420" height="38" rx="2" class="diagram-box"></rect>
            <text x="430" y="184" text-anchor="middle" class="diagram-text">Route matcher</text>
            <text x="430" y="200" text-anchor="middle" class="diagram-subtext">exact, specific, default, fallback</text>
            <path d="M430 206.625 V225" class="diagram-line" marker-end="url(#pipeline-arrow)"></path>

            <rect x="220" y="230" width="420" height="38" rx="2" class="diagram-box"></rect>
            <text x="430" y="246" text-anchor="middle" class="diagram-text">Update scope</text>
            <text x="430" y="262" text-anchor="middle" class="diagram-subtext">per-update DI scope</text>
            <path d="M430 268.625 V287" class="diagram-line" marker-end="url(#pipeline-arrow)"></path>

            <rect x="220" y="292" width="420" height="38" rx="2" class="diagram-box"></rect>
            <text x="430" y="308" text-anchor="middle" class="diagram-text">Guards</text>
            <text x="430" y="324" text-anchor="middle" class="diagram-subtext">deny stops the route</text>
            <path d="M430 330.625 V349" class="diagram-line" marker-end="url(#pipeline-arrow)"></path>

            <rect x="220" y="354" width="420" height="38" rx="2" class="diagram-box"></rect>
            <text x="430" y="370" text-anchor="middle" class="diagram-text">Middleware chain</text>
            <text x="430" y="386" text-anchor="middle" class="diagram-subtext">log scope outermost</text>
            <path d="M430 392.625 V411" class="diagram-line" marker-end="url(#pipeline-arrow)"></path>

            <rect x="220" y="416" width="420" height="38" rx="2" class="diagram-box-ok"></rect>
            <text x="430" y="432" text-anchor="middle" class="diagram-text">Generated invoker</text>
            <text x="430" y="448" text-anchor="middle" class="diagram-subtext">direct call, no reflection</text>
            <path d="M430 454.625 V473" class="diagram-line" marker-end="url(#pipeline-arrow)"></path>

            <rect x="220" y="478" width="420" height="38" rx="2" class="diagram-box"></rect>
            <text x="430" y="494" text-anchor="middle" class="diagram-text">IUpdateErrorHandler</text>
            <text x="430" y="510" text-anchor="middle" class="diagram-subtext">classifies escaped failures</text>

            <text x="430" y="542" text-anchor="middle" class="diagram-subtext">
                No match is acknowledged without a handler call. One update creates one scope and runs one handler.
            </text>
        </svg>
        <template #caption>The runtime pipeline shared by polling, webhooks and in-process dispatch.</template>
    </DiagramFrame>
</template>
