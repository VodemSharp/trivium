export interface NavItem {
    slug: string;
    title: string;
    description: string;
}

export interface NavSection {
    id: "concepts" | "quickstart" | "cookbook" | "operations";
    title: string;
    tagline: string;
    items: NavItem[];
}

export const sections: NavSection[] = [
    {
        id: "concepts",
        title: "Concepts",
        tagline: "How Trivium turns one Telegram update into one handler call.",
        items: [
            {
                slug: "concepts",
                title: "Overview",
                description: "The mental model: one update, one route, compiled at build time.",
            },
            {
                slug: "concepts/how-it-works",
                title: "How it works",
                description: "The runtime pipeline from transport to handler, and where your code runs.",
            },
            {
                slug: "concepts/routing",
                title: "Routing model",
                description: "Templates, matching precedence, arguments, guards and middleware.",
            },
            {
                slug: "concepts/hosting",
                title: "Hosting and delivery",
                description: "Polling, webhooks, multi-bot hosting, command sync and health.",
            },
        ],
    },
    {
        id: "quickstart",
        title: "Quickstart",
        tagline: "From an empty folder to a running bot, step by step.",
        items: [
            {
                slug: "quickstart",
                title: "Overview",
                description: "Prerequisites and the fastest path to a running bot.",
            },
            {
                slug: "quickstart/polling",
                title: "Polling quickstart",
                description: "Create, configure and run a polling bot.",
            },
            {
                slug: "quickstart/webhook",
                title: "Webhook quickstart",
                description: "Create, configure and expose a webhook bot.",
            },
        ],
    },
    {
        id: "cookbook",
        title: "Cookbook",
        tagline: "Task-focused recipes built on Trivium's public API.",
        items: [
            {
                slug: "cookbook",
                title: "Overview",
                description: "What each recipe covers and which packages it uses.",
            },
            {
                slug: "cookbook/callbacks",
                title: "Callback keyboards",
                description: "Inline keyboards, colon-separated callback templates and state re-checks.",
            },
            {
                slug: "cookbook/pagination",
                title: "Pagination",
                description: "Page through lists with inline navigation and stable callback data.",
            },
            {
                slug: "cookbook/media",
                title: "Media",
                description: "Send, receive and download photos, documents and media groups.",
            },
            {
                slug: "cookbook/payments",
                title: "Payments",
                description: "Pre-checkout, successful payments, Stars and idempotency.",
            },
            {
                slug: "cookbook/business-bots",
                title: "Business bots",
                description: "Route business connections, messages, edits and deletions.",
            },
            {
                slug: "cookbook/localization",
                title: "Localization",
                description: "Localized command manifests and application messages.",
            },
            {
                slug: "cookbook/multi-bot",
                title: "Multi-bot hosts",
                description: "Run several bots in one process with isolated routes and storage.",
            },
            {
                slug: "cookbook/testing",
                title: "Testing",
                description: "Deterministic handler tests with Trivium.Testing.",
            },
        ],
    },
    {
        id: "operations",
        title: "Operations",
        tagline: "Configuration, deployment and day-two operations.",
        items: [
            {
                slug: "operations",
                title: "Overview",
                description: "The production checklist and where each topic lives.",
            },
            {
                slug: "operations/configuration",
                title: "Configuration",
                description: "Host options, webhook, deduplication, rate limits and telemetry.",
            },
            {
                slug: "operations/webhooks",
                title: "Webhooks",
                description: "Registration, secret rotation, allowlists, limits and health.",
            },
            {
                slug: "operations/scaling",
                title: "Scaling and resilience",
                description: "Shared deduplication, shared rate limits, retries and backpressure.",
            },
            {
                slug: "operations/observability",
                title: "Observability",
                description: "Traces, metrics, logs, dashboards and redaction.",
            },
        ],
    },
];

export const flatItems: NavItem[] = sections.flatMap((section) => section.items);

export function sectionHome(section: NavSection): NavItem {
    const item = section.items[0];

    if (item === undefined) {
        throw new Error(`Documentation section has no items: ${section.id}`);
    }

    return item;
}

export function sectionForSlug(slug: string): NavSection {
    const section = sections.find((candidate) => candidate.items.some((item) => item.slug === slug));

    if (section === undefined) {
        throw new Error(`Unknown documentation slug: ${slug}`);
    }

    return section;
}

export function itemForSlug(slug: string): NavItem | undefined {
    return flatItems.find((item) => item.slug === slug);
}

export function adjacentItems(slug: string): { previous: NavItem | undefined; next: NavItem | undefined } {
    const index = flatItems.findIndex((item) => item.slug === slug);

    if (index === -1) {
        return { previous: undefined, next: undefined };
    }

    return {
        previous: flatItems[index - 1],
        next: flatItems[index + 1],
    };
}

export function slugToHref(slug: string): string {
    return slug === "" ? "/" : `/${slug}/`;
}
