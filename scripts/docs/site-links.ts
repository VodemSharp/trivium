import { existsSync, readFileSync, readdirSync, statSync } from "node:fs";
import { dirname, extname, isAbsolute, join, relative, resolve, sep } from "node:path";

export interface SiteLinkDiagnostic {
    file: string;
    line: number;
    message: string;
}

interface ExtractedLink {
    attribute: "href" | "src";
    target: string;
    line: number;
}

interface ExtractedCssUrl {
    target: string;
    line: number;
}

const ExternalTargetPattern = /^(?:[a-z][a-z0-9+.-]*:|\/\/|#|$)/i;
const LinkAttributePattern = /\b(href|src)="([^"]*)"/g;
const IdPattern = /\bid="([^"]+)"/g;
const CssUrlPattern = /url\(\s*(['"]?)([^'")]+)\1\s*\)/g;

function extractLinks(html: string): ExtractedLink[] {
    const links: ExtractedLink[] = [];
    const lines = html.split(/\r?\n/);

    for (let index = 0; index < lines.length; index += 1) {
        LinkAttributePattern.lastIndex = 0;
        let match = LinkAttributePattern.exec(lines[index]);

        while (match !== null) {
            links.push({
                attribute: match[1] as "href" | "src",
                target: decodeEntities(match[2]),
                line: index + 1,
            });
            match = LinkAttributePattern.exec(lines[index]);
        }
    }

    return links;
}

function extractCssUrls(css: string): ExtractedCssUrl[] {
    const urls: ExtractedCssUrl[] = [];
    const lines = css.split(/\r?\n/);

    for (let index = 0; index < lines.length; index += 1) {
        CssUrlPattern.lastIndex = 0;
        let match = CssUrlPattern.exec(lines[index] ?? "");

        while (match !== null) {
            urls.push({
                target: match[2] ?? "",
                line: index + 1,
            });
            match = CssUrlPattern.exec(lines[index] ?? "");
        }
    }

    return urls;
}

function tryDecodeUriComponent(value: string): string | undefined {
    try {
        return decodeURIComponent(value);
    } catch {
        return undefined;
    }
}

function decodeEntities(value: string): string {
    return value
        .replaceAll("&amp;", "&")
        .replaceAll("&quot;", '"')
        .replaceAll("&#39;", "'")
        .replaceAll("&lt;", "<")
        .replaceAll("&gt;", ">");
}

function listFiles(directory: string, extension: string, collected: string[] = []): string[] {
    for (const entry of readdirSync(directory, { withFileTypes: true })) {
        const path = join(directory, entry.name);

        if (entry.isDirectory()) {
            listFiles(path, extension, collected);
            continue;
        }

        if (entry.isFile() && entry.name.endsWith(extension)) {
            collected.push(path);
        }
    }

    return collected;
}

function collectIds(html: string): Set<string> {
    const ids = new Set<string>();

    IdPattern.lastIndex = 0;
    let match = IdPattern.exec(html);

    while (match !== null) {
        ids.add(match[1]);
        match = IdPattern.exec(html);
    }

    return ids;
}

function isInside(directory: string, candidate: string): boolean {
    const rel = relative(directory, candidate);
    return rel === "" || (!rel.startsWith("..") && !rel.startsWith(sep) && !/^[a-z]:/i.test(rel));
}

export function checkSiteLinks(
    distDirectory: string,
    siteBase = "/trivium/",
): SiteLinkDiagnostic[] {
    const root = resolve(distDirectory);
    const base = siteBase.endsWith("/") ? siteBase : `${siteBase}/`;
    const diagnostics: SiteLinkDiagnostic[] = [];
    const htmlCache = new Map<string, Set<string>>();

    if (!existsSync(root) || !statSync(root).isDirectory()) {
        return [{ file: root, line: 0, message: `site output directory does not exist: ${root}` }];
    }

    const htmlFiles = listFiles(root, ".html");

    if (htmlFiles.length === 0) {
        return [{ file: root, line: 0, message: "site output contains no HTML files" }];
    }

    for (const htmlFile of htmlFiles) {
        const relativeFile = relative(root, htmlFile).split(sep).join("/");
        const html = readFileSync(htmlFile, "utf8");

        for (const link of extractLinks(html)) {
            if (link.target === "" || ExternalTargetPattern.test(link.target)) {
                if (link.attribute === "src" && link.target === "") {
                    diagnostics.push({
                        file: relativeFile,
                        line: link.line,
                        message: `empty src attribute`,
                    });
                }

                if (link.target.startsWith("#") && link.target.length > 1) {
                    const localIds = htmlCache.get(htmlFile) ?? collectIds(html);

                    htmlCache.set(htmlFile, localIds);

                    if (!localIds.has(link.target.slice(1))) {
                        diagnostics.push({
                            file: relativeFile,
                            line: link.line,
                            message: `missing anchor "${link.target}" on the same page`,
                        });
                    }
                }

                continue;
            }

            if (!link.target.startsWith("/")) {
                diagnostics.push({
                    file: relativeFile,
                    line: link.line,
                    message: `relative link is not supported by the checker: "${link.target}"`,
                });
                continue;
            }

            if (!link.target.startsWith(base)) {
                diagnostics.push({
                    file: relativeFile,
                    line: link.line,
                    message: `internal link is outside the site base "${base}": "${link.target}"`,
                });
                continue;
            }

            const withoutBase = link.target.slice(base.length);
            const [pathPart, fragmentPart] = withoutBase.split("#");
            const cleanPath = pathPart.split("?")[0];
            const decodedPath = tryDecodeUriComponent(cleanPath);

            if (decodedPath === undefined) {
                diagnostics.push({
                    file: relativeFile,
                    line: link.line,
                    message: `malformed percent-encoding in link "${link.target}"`,
                });
                continue;
            }

            let targetFile = resolve(root, decodedPath);

            if (!isInside(root, targetFile)) {
                diagnostics.push({
                    file: relativeFile,
                    line: link.line,
                    message: `link escapes the site output directory: "${link.target}"`,
                });
                continue;
            }

            if (cleanPath === "" || cleanPath.endsWith("/")) {
                targetFile = join(targetFile, "index.html");
            } else if (!existsSync(targetFile) && extname(targetFile) === "") {
                targetFile = join(targetFile, "index.html");
            }

            if (!existsSync(targetFile) || !statSync(targetFile).isFile()) {
                diagnostics.push({
                    file: relativeFile,
                    line: link.line,
                    message: `missing build target for "${link.target}"`,
                });
                continue;
            }

            if (fragmentPart !== undefined && fragmentPart !== "" && targetFile.endsWith(".html")) {
                const targetIds = htmlCache.get(targetFile) ?? collectIds(readFileSync(targetFile, "utf8"));

                htmlCache.set(targetFile, targetIds);

                if (!targetIds.has(fragmentPart)) {
                    diagnostics.push({
                        file: relativeFile,
                        line: link.line,
                        message: `missing anchor "#${fragmentPart}" in "${link.target}"`,
                    });
                }
            }
        }
    }

    for (const cssFile of listFiles(root, ".css")) {
        const relativeFile = relative(root, cssFile).split(sep).join("/");
        const css = readFileSync(cssFile, "utf8");

        for (const url of extractCssUrls(css)) {
            if (url.target === "" || ExternalTargetPattern.test(url.target)) {
                continue;
            }

            const cleanTarget = url.target.split("#")[0].split("?")[0];

            if (cleanTarget === "") {
                continue;
            }

            let targetFile: string;

            if (cleanTarget.startsWith("/")) {
                if (!cleanTarget.startsWith(base)) {
                    diagnostics.push({
                        file: relativeFile,
                        line: url.line,
                        message: `internal asset is outside the site base "${base}": "${url.target}"`,
                    });
                    continue;
                }

                const decodedTarget = tryDecodeUriComponent(cleanTarget.slice(base.length));

                if (decodedTarget === undefined) {
                    diagnostics.push({
                        file: relativeFile,
                        line: url.line,
                        message: `malformed percent-encoding in CSS asset "${url.target}"`,
                    });
                    continue;
                }

                targetFile = resolve(root, decodedTarget);
            } else {
                const decodedTarget = tryDecodeUriComponent(cleanTarget);

                if (decodedTarget === undefined) {
                    diagnostics.push({
                        file: relativeFile,
                        line: url.line,
                        message: `malformed percent-encoding in CSS asset "${url.target}"`,
                    });
                    continue;
                }

                targetFile = resolve(dirname(cssFile), decodedTarget);
            }

            if (!isInside(root, targetFile)) {
                diagnostics.push({
                    file: relativeFile,
                    line: url.line,
                    message: `asset escapes the site output directory: "${url.target}"`,
                });
                continue;
            }

            if (!existsSync(targetFile) || !statSync(targetFile).isFile()) {
                diagnostics.push({
                    file: relativeFile,
                    line: url.line,
                    message: `missing CSS asset "${url.target}"`,
                });
            }
        }
    }

    return diagnostics;
}

export function formatSiteLinkDiagnostic(root: string, diagnostic: SiteLinkDiagnostic): string {
    if (diagnostic.line <= 0) {
        return `${diagnostic.file}: ${diagnostic.message}`;
    }

    const file = isAbsolute(diagnostic.file)
        ? relative(root, diagnostic.file)
        : diagnostic.file;

    return `${file.split(sep).join("/")}:${diagnostic.line}: ${diagnostic.message}`;
}

export function siteBaseFromArgument(value: string | undefined): string {
    return value === undefined || value === "" ? "/trivium/" : value;
}
