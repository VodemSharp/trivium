import { createHighlighter, type Highlighter, type ShikiTransformer, type ThemedToken } from "shiki";

import { riderDark, riderLight } from "~/themes/rider";
import type { CodeLanguage } from "~/types/docs";

const typeQualifierPattern = /(?<![A-Za-z0-9_.])([A-Z][A-Za-z0-9_]*)\./g;

let highlighterPromise: Promise<Highlighter> | undefined;

function getHighlighter(): Promise<Highlighter> {
    highlighterPromise ??= createHighlighter({
        themes: [riderLight, riderDark],
        langs: ["bash", "csharp", "sql", "text"],
    });

    return highlighterPromise;
}

function isDefaultInkToken(token: ThemedToken): boolean {
    const style = token.htmlStyle;

    if (style === undefined || typeof style === "string") {
        return false;
    }

    return (
        style["--shiki-light"]?.toLowerCase() === "#383838" &&
        style["--shiki-dark"]?.toLowerCase() === "#bdbdbd"
    );
}

function colorTypeQualifiers(token: ThemedToken): ThemedToken[] {
    const content = token.content;
    const tokens: ThemedToken[] = [];
    let lastIndex = 0;

    for (const match of content.matchAll(typeQualifierPattern)) {
        const word = match[1];

        if (word === undefined || match.index === undefined) {
            continue;
        }

        if (match.index > lastIndex) {
            tokens.push({
                ...token,
                content: content.slice(lastIndex, match.index),
                offset: token.offset + lastIndex,
            });
        }

        tokens.push({
            ...token,
            content: word,
            offset: token.offset + match.index,
            htmlStyle: {
                "--shiki-light": "#6B2FBA",
                "--shiki-dark": "#C191FF",
            },
        });
        lastIndex = match.index + word.length;
    }

    if (tokens.length === 0) {
        return [token];
    }

    if (lastIndex < content.length) {
        tokens.push({
            ...token,
            content: content.slice(lastIndex),
            offset: token.offset + lastIndex,
        });
    }

    return tokens;
}

const riderTypeQualifierTransformer: ShikiTransformer = {
    name: "rider-type-qualifiers",
    tokens(tokens) {
        return tokens.map((line) =>
            line.flatMap((token) =>
                isDefaultInkToken(token) && token.content.includes(".")
                    ? colorTypeQualifiers(token)
                    : [token],
            ),
        );
    },
};

export async function highlightCode(code: string, lang: CodeLanguage): Promise<string> {
    const highlighter = await getHighlighter();

    return highlighter.codeToHtml(code, {
        lang,
        themes: {
            light: riderLight,
            dark: riderDark,
        },
        defaultColor: false,
        transformers: lang === "csharp" ? [riderTypeQualifierTransformer] : [],
    });
}
