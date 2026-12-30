#!/usr/bin/env bun

/**
 * Verifies internal links, assets and heading anchors in the built Nuxt site output.
 *
 * The site is served from a GitHub Pages project path (`/trivium/`), so every root-relative
 * `href`/`src` must stay inside that base. CSS `url(...)` references are checked relative to the
 * stylesheet. External URLs, mailto and data links are ignored.
 *
 * Exit codes: 0 when the site has no broken internal links, 1 otherwise.
 */

import { resolve } from "node:path";

import { checkSiteLinks, formatSiteLinkDiagnostic, siteBaseFromArgument } from "./site-links";

const root = resolve(import.meta.dir, "../..");
const distArgument = process.argv.find((argument) => argument.startsWith("--dist="));
const distDirectory = resolve(root, distArgument?.slice(7) ?? "site/.output/public");
const baseArgument = process.argv.find((argument) => argument.startsWith("--base="))?.slice(7);
const siteBase = siteBaseFromArgument(baseArgument);
const diagnostics = checkSiteLinks(distDirectory, siteBase);

for (const diagnostic of diagnostics) {
    console.error(formatSiteLinkDiagnostic(distDirectory, diagnostic));
}

if (diagnostics.length > 0) {
    console.error(`\nSite link check failed with ${diagnostics.length} error(s).`);
    process.exit(1);
}

console.log(`Site link check passed for ${distDirectory} (base ${siteBase}).`);
