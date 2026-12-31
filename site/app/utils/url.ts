const siteOrigin = "https://vodemsharp.github.io";

function normalizeBase(base: string): string {
    return base.endsWith("/") ? base : `${base}/`;
}

/** Prefixes a root-relative site path with the configured GitHub Pages base. */
export function withBase(path = "", base = "/trivium/"): string {
    if (path === "" || /^(?:[a-z][a-z0-9+.-]*:|\/\/|#)/i.test(path)) {
        return path;
    }

    const configuredBase = normalizeBase(base);

    if (path.startsWith(configuredBase)) {
        return path;
    }

    return `${configuredBase}${path.replace(/^\/+/, "")}`;
}

/** Returns the absolute URL for a site path. */
export function canonicalUrl(path = "", base = "/trivium/"): string {
    return `${siteOrigin}${withBase(path, base)}`;
}
