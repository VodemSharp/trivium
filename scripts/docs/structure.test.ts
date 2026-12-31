import { describe, expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { dirname, relative, resolve } from "node:path";

import { listMarkdownFiles } from "./files";
import { parseDocument, parseFrontmatter } from "./markdown";

const root = resolve(import.meta.dir, "../..");
const docsDirectory = resolve(root, "docs");
const indexFile = resolve(docsDirectory, "README.md");
const solutionFile = resolve(root, "Trivium.slnx");

function isUnderDocs(file: string): boolean {
    const path = relative(docsDirectory, file);
    return path !== "" && !path.startsWith("..");
}

function docsFiles(): string[] {
    return listMarkdownFiles(root)
        .filter(isUnderDocs)
        .sort((left, right) => left.localeCompare(right));
}

function indexTargets(): Set<string> {
    const document = parseDocument(readFileSync(indexFile, "utf8"));
    const targets = new Set<string>();

    for (const link of document.links) {
        const target = link.target;
        if (target === "" || /^(https?:|mailto:|tel:)/.test(target)) {
            continue;
        }

        const withoutAnchor = target.split("#")[0].split("?")[0];
        if (withoutAnchor === "") {
            continue;
        }

        targets.add(resolve(dirname(indexFile), decodeURIComponent(withoutAnchor)));
    }

    return targets;
}

describe("documentation index", () => {
    test("lists every markdown document under docs", () => {
        const targets = indexTargets();
        const missing = docsFiles()
            .filter((file) => file !== indexFile)
            .filter((file) => !targets.has(file))
            .map((file) => relative(root, file));

        expect(missing).toEqual([]);
    });
});

describe("documentation solution entries", () => {
    test("lists every managed markdown file in Trivium.slnx without sample READMEs", () => {
        const solution = readFileSync(solutionFile, "utf8");
        const listed = [...solution.matchAll(/<File Path="([^"]+\.md)" \/>/g)]
            .map((match) => match[1])
            .sort((left, right) => left.localeCompare(right));
        const expected = listMarkdownFiles(root)
            .map((file) => relative(root, file).replaceAll("\\", "/"))
            .filter((file) => !/^samples\/[^/]+\/README\.md$/.test(file))
            .sort((left, right) => left.localeCompare(right));

        expect(listed).toEqual(expected);
    });
});

describe("documentation frontmatter", () => {
    test("every markdown document has title and ISO last_reviewed", () => {
        const problems: string[] = [];

        for (const file of docsFiles()) {
            const frontmatter = parseFrontmatter(readFileSync(file, "utf8"));
            const path = relative(root, file);

            if (!frontmatter.present) {
                problems.push(`${path}: missing frontmatter`);
                continue;
            }

            if (frontmatter.title === null || frontmatter.title.trim() === "") {
                problems.push(`${path}: missing title`);
            }

            if (frontmatter.lastReviewed === null || !/^\d{4}-\d{2}-\d{2}$/.test(frontmatter.lastReviewed)) {
                problems.push(`${path}: missing or malformed last_reviewed`);
            }
        }

        expect(problems).toEqual([]);
    });
});
