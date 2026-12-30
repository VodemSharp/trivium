import { describe, expect, test } from "bun:test";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";

import { extractPreviewRegion } from "../../site/app/lib/previewCode";

const root = resolve(import.meta.dir, "../..");
const previewSnippet = resolve(root, "site/snippets/Preview/ProductPreviewSnippet.cs");
const regions = ["start", "choose", "widget", "invoice", "precheckout"];

describe("landing preview code", () => {
    test("dedents extracted region lines and trims trailing whitespace", () => {
        const source = [
            "internal static class Example",
            "{",
            "    #region demo",
            "        var value = 1;",
            "        if (value > 0)",
            "        {",
            "            value++;",
            "        }   ",
            "    #endregion demo",
            "}",
        ].join("\n");

        expect(extractPreviewRegion(source, "Example.cs", "demo")).toBe(
            ["var value = 1;", "if (value > 0)", "{", "    value++;", "}"].join("\n"),
        );
    });

    test("keeps preview card lines within the desktop card width", () => {
        const source = readFileSync(previewSnippet, "utf8");

        for (const region of regions) {
            const code = extractPreviewRegion(source, "ProductPreviewSnippet.cs", region);
            const longest = Math.max(...code.split("\n").map((line) => line.length));

            expect(longest).toBeLessThanOrEqual(48);
        }
    });
});
