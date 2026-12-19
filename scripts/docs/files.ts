/**
 * Lists repository files the docs tooling should look at.
 *
 * The source of truth is `.gitignore`: `git ls-files` returns tracked and untracked files and,
 * with `--exclude-standard`, drops everything ignored (node_modules, bin, obj, .obsidian, ...).
 * Deleted-but-still-tracked files are filtered out, because the tooling reads every path it gets.
 *
 * Outside a git checkout (a plain tarball) a small directory walk is used instead.
 */

import { execFileSync } from "node:child_process";
import { existsSync, readdirSync } from "node:fs";
import { extname, join } from "node:path";

const FallbackSkippedDirectories = new Set([
    "node_modules",
    ".git",
    ".obsidian",
    ".trash",
    ".opencode",
    "bin",
    "obj",
    "artifacts",
    "TestResults",
    "coverage",
    "dist",
]);

const MaxGitOutputBytes = 64 * 1024 * 1024;

function listGitFiles(root: string, pathspecs: string[]): string[] | null {
    let output: string;

    try {
        output = execFileSync(
            "git",
            ["ls-files", "-co", "--exclude-standard", "--deduplicate", "-z", "--", ...pathspecs],
            {
                cwd: root,
                encoding: "utf8",
                stdio: ["ignore", "pipe", "ignore"],
                maxBuffer: MaxGitOutputBytes,
            });
    } catch {
        return null;
    }

    const files: string[] = [];
    for (const entry of output.split("\0")) {
        if (entry === "") {
            continue;
        }

        const file = join(root, entry);
        if (existsSync(file)) {
            files.push(file);
        }
    }

    return files;
}

export function listMarkdownFiles(root: string): string[] {
    return listGitFiles(root, ["*.md"]) ?? walkDirectories(root, (path) => extname(path) === ".md");
}

export function listDocumentationFiles(root: string): string[] {
    return listGitFiles(root, ["docs"]) ?? walkDirectories(join(root, "docs"), () => true);
}

function walkDirectories(
    directory: string,
    predicate: (path: string) => boolean,
    collected: string[] = []
): string[] {
    for (const entry of readdirSync(directory, { withFileTypes: true })) {
        if (entry.isDirectory()) {
            if (!FallbackSkippedDirectories.has(entry.name)) {
                walkDirectories(join(directory, entry.name), predicate, collected);
            }
            continue;
        }

        // Symlinks report isDirectory() === false, so a link cycle cannot make this recurse forever.
        if (entry.isFile()) {
            const file = join(directory, entry.name);
            if (predicate(file)) {
                collected.push(file);
            }
        }
    }

    return collected;
}
