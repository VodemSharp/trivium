import { afterEach, describe, expect, test } from "bun:test";
import { mkdtempSync, mkdirSync, rmSync, writeFileSync } from "node:fs";
import { tmpdir } from "node:os";
import { join } from "node:path";

import { checkSiteLinks, formatSiteLinkDiagnostic } from "./site-links";

const createdDirectories: string[] = [];

function createSite(files: Record<string, string>): string {
    const root = mkdtempSync(join(tmpdir(), "trivium-site-check-"));

    createdDirectories.push(root);

    for (const [path, contents] of Object.entries(files)) {
        const file = join(root, path);

        mkdirSync(join(file, ".."), { recursive: true });
        writeFileSync(file, contents);
    }

    return root;
}

afterEach(() => {
    while (createdDirectories.length > 0) {
        const directory = createdDirectories.pop();

        if (directory !== undefined) {
            rmSync(directory, { recursive: true, force: true });
        }
    }
});

describe("built site link checker", () => {
    test("accepts valid internal pages, assets and anchors", () => {
        const root = createSite({
            "index.html": `<a href="/trivium/">Home</a><a href="/trivium/start/#setup">Start</a><img src="/trivium/logo.svg">`,
            "start/index.html": `<h2 id="setup">Setup</h2><a href="#setup">Self</a><a href="https://example.com">External</a>`,
            "logo.svg": "<svg></svg>",
        });

        expect(checkSiteLinks(root)).toEqual([]);
    });

    test("reports missing pages, anchors and links outside the base", () => {
        const root = createSite({
            "index.html": [
                `<a href="/trivium/missing/">Missing</a>`,
                `<a href="/quickstart/">Outside base</a>`,
                `<a href="/trivium/start/#nowhere">Bad anchor</a>`,
                `<img src="/trivium/missing.svg">`,
            ].join("\n"),
            "start/index.html": `<h2 id="setup">Setup</h2>`,
        });

        const messages = checkSiteLinks(root).map((diagnostic) => diagnostic.message);

        expect(messages).toEqual([
            'missing build target for "/trivium/missing/"',
            'internal link is outside the site base "/trivium/": "/quickstart/"',
            'missing anchor "#nowhere" in "/trivium/start/#nowhere"',
            'missing build target for "/trivium/missing.svg"',
        ]);
    });

    test("reports a missing self anchor", () => {
        const root = createSite({
            "index.html": `<a href="#missing">Jump</a>`,
        });

        const messages = checkSiteLinks(root).map((diagnostic) => diagnostic.message);

        expect(messages).toEqual(['missing anchor "#missing" on the same page']);
    });

    test("formats diagnostics with the output-relative file path", () => {
        const root = createSite({
            "start/index.html": `<a href="/trivium/missing/">Missing</a>`,
        });
        const diagnostics = checkSiteLinks(root);
        const diagnostic = diagnostics[0];

        expect(diagnostics).toHaveLength(1);

        if (diagnostic === undefined) {
            throw new Error("Expected one site link diagnostic.");
        }

        expect(formatSiteLinkDiagnostic(root, diagnostic)).toBe(
            'start/index.html:1: missing build target for "/trivium/missing/"',
        );
    });

    test("reports an empty site output directory", () => {
        const root = createSite({});
        const messages = checkSiteLinks(root).map((diagnostic) => diagnostic.message);

        expect(messages).toEqual(["site output contains no HTML files"]);
    });

    test("checks relative CSS assets and ignores external or data URLs", () => {
        const root = createSite({
            "index.html": `<a href="/trivium/">Home</a>`,
            "_nuxt/styles.css": [
                `@font-face { src: url("../fonts/ok.woff2") format("woff2"); }`,
                `.icon { background: url(data:image/png;base64,AAAA); }`,
                `.remote { background: url("https://example.com/image.png"); }`,
            ].join("\n"),
            "fonts/ok.woff2": "",
        });

        expect(checkSiteLinks(root)).toEqual([]);
    });

    test("reports missing CSS assets", () => {
        const root = createSite({
            "index.html": `<a href="/trivium/">Home</a>`,
            "_nuxt/styles.css": `@font-face { src: url("../fonts/missing.woff2"); }`,
        });

        expect(checkSiteLinks(root).map((diagnostic) => diagnostic.message)).toEqual([
            'missing CSS asset "../fonts/missing.woff2"',
        ]);
    });

    test("reports malformed percent-encoding instead of throwing", () => {
        const root = createSite({
            "index.html": [
                `<a href="/trivium/%E0%A4%A">Bad link</a>`,
            ].join("\n"),
            "_nuxt/styles.css": `.icon { background: url("../fonts/%E0%A4%A.woff2"); }`,
        });

        expect(checkSiteLinks(root).map((diagnostic) => diagnostic.message)).toEqual([
            'malformed percent-encoding in link "/trivium/%E0%A4%A"',
            'malformed percent-encoding in CSS asset "../fonts/%E0%A4%A.woff2"',
        ]);
    });
});
