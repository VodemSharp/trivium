import { flatItems } from "./app/data/navigation";

const routes = ["/", ...flatItems.map((item) => `/${item.slug}/`)];
const themeInitScript = `(() => {
    let stored = null;

    try {
        stored = localStorage.getItem("trivium-theme");
    } catch {
        stored = null;
    }

    const requested = new URLSearchParams(window.location.search).get("theme");
    const theme =
        requested === "light" || requested === "dark"
            ? requested
            : stored === "light" || stored === "dark"
              ? stored
              : window.matchMedia("(prefers-color-scheme: dark)").matches
                ? "dark"
                : "light";

    document.documentElement.dataset.theme = theme;
})();`;

export default defineNuxtConfig({
    compatibilityDate: "2026-12-25",
    devtools: { enabled: false },
    ssr: true,
    components: [{ path: "~/components/content", pathPrefix: false }, "~/components"],
    app: {
        baseURL: "/trivium/",
        head: {
            htmlAttrs: { lang: "en" },
            meta: [
                { charset: "utf-8" },
                { name: "viewport", content: "width=device-width, initial-scale=1" },
                { name: "theme-color", content: "#f7f7f3" },
                { property: "og:type", content: "website" },
                { name: "twitter:card", content: "summary" },
            ],
            link: [
                { rel: "icon", type: "image/svg+xml", href: "/trivium/logo.svg" },
                {
                    rel: "preload",
                    href: "/trivium/fonts/special-gothic-condensed-one-400-latin.woff2",
                    as: "font",
                    type: "font/woff2",
                    crossorigin: "anonymous",
                },
                {
                    rel: "preload",
                    href: "/trivium/fonts/public-sans-latin.woff2",
                    as: "font",
                    type: "font/woff2",
                    crossorigin: "anonymous",
                },
                {
                    rel: "preload",
                    href: "/trivium/fonts/courier-prime-400-latin.woff2",
                    as: "font",
                    type: "font/woff2",
                    crossorigin: "anonymous",
                },
                {
                    rel: "preload",
                    href: "/trivium/fonts/courier-prime-700-latin.woff2",
                    as: "font",
                    type: "font/woff2",
                    crossorigin: "anonymous",
                },
            ],
            script: [
                {
                    key: "trivium-theme-init",
                    innerHTML: themeInitScript,
                    tagPosition: "head",
                },
            ],
        },
    },
    css: ["~/assets/css/fonts.css", "~/assets/css/base.css", "~/assets/css/docs.css"],
    vite: {
        plugins: [
            // Nuxt 4.7.1 still sets Vite's deprecated `css.devSourcemap`; move it to `dev.sourcemap.css`.
            {
                name: "trivium:css-dev-sourcemap-compat",
                config(config) {
                    const css = config.css;

                    if (css?.devSourcemap === undefined) {
                        return;
                    }

                    const sourcemap = config.dev?.sourcemap;
                    const current =
                        typeof sourcemap === "object" && sourcemap !== null
                            ? sourcemap
                            : typeof sourcemap === "boolean"
                              ? { js: sourcemap, css: sourcemap }
                              : {};

                    config.dev = {
                        ...config.dev,
                        sourcemap: { ...current, css: current.css ?? css.devSourcemap },
                    };
                    delete css.devSourcemap;
                },
            },
        ],
    },
    experimental: {
        prerenderErrorPages: true,
    },
    nitro: {
        preset: "github_pages",
        prerender: {
            crawlLinks: false,
            routes,
            failOnError: true,
        },
    },
});
