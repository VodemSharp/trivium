#!/usr/bin/env bun

/**
 * Serves the built static site under its GitHub Pages base path for local review.
 *
 * The Nuxt GitHub Pages preset writes site files at the artifact root; locally the site must
 * still be mounted at `/trivium/` so root-relative links and assets resolve as they do on Pages.
 */

import { existsSync, readFileSync, statSync } from "node:fs";
import { extname, join, relative, resolve, sep } from "node:path";

import { siteBaseFromArgument } from "./site-links";

const root = resolve(import.meta.dir, "../../site/.output/public");
const base = siteBaseFromArgument(process.argv.find((argument) => argument.startsWith("--base="))?.slice(7));
const portArgument = process.argv.find((argument) => argument.startsWith("--port="));
const port = Number(portArgument?.slice(7) ?? process.env.PORT ?? "4173");
const contentTypes: Record<string, string> = {
    ".css": "text/css; charset=utf-8",
    ".html": "text/html; charset=utf-8",
    ".js": "text/javascript; charset=utf-8",
    ".json": "application/json; charset=utf-8",
    ".svg": "image/svg+xml",
    ".txt": "text/plain; charset=utf-8",
    ".wasm": "application/wasm",
    ".webp": "image/webp",
    ".woff2": "font/woff2",
};

if (!existsSync(root) || !statSync(root).isDirectory()) {
    console.error(`Site output directory does not exist: ${root}. Run \`bun run docs:build\` first.`);
    process.exit(1);
}

function isInside(directory: string, candidate: string): boolean {
    const path = relative(directory, candidate);
    return path === "" || (!path.startsWith("..") && !path.startsWith(sep) && !/^[a-z]:/i.test(path));
}

function notFound(): Response {
    const page = readFileSync(join(root, "404.html"), "utf8");
    return new Response(page, {
        status: 404,
        headers: { "content-type": contentTypes[".html"] },
    });
}

const server = Bun.serve({
    port,
    fetch(request) {
        const url = new URL(request.url);
        let pathname: string;

        try {
            pathname = decodeURIComponent(url.pathname);
        } catch {
            return notFound();
        }

        if (!pathname.startsWith(base)) {
            return notFound();
        }

        const requested = pathname.slice(base.length);
        let file = resolve(root, requested);

        if (!isInside(root, file)) {
            return notFound();
        }

        if (requested === "" || requested.endsWith("/")) {
            file = join(file, "index.html");
        } else if (existsSync(file) && statSync(file).isDirectory()) {
            file = join(file, "index.html");
        } else if (!existsSync(file) && extname(file) === "") {
            file = join(file, "index.html");
        }

        if (!existsSync(file) || !statSync(file).isFile()) {
            return notFound();
        }

        return new Response(request.method === "HEAD" ? null : readFileSync(file), {
            headers: {
                "content-type": contentTypes[extname(file)] ?? "application/octet-stream",
            },
        });
    },
});

console.log(`Previewing ${root} at http://localhost:${server.port}${base}`);
