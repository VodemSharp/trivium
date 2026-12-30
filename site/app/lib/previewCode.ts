const keywords = new Set([
    "async",
    "await",
    "false",
    "new",
    "null",
    "out",
    "public",
    "return",
    "static",
    "true",
    "var",
]);

const types = new Set([
    "CancellationToken",
    "ChatId",
    "DateTime",
    "DateTimeOffset",
    "InlineKeyboardMarkup",
    "InputFile",
    "Message",
    "ParseMode",
    "PassStartDateWidget",
    "Task",
    "TimeSpan",
    "TriviumContext",
]);

function escapeHtml(value: string): string {
    return value.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;");
}

function readQuoted(source: string, quoteIndex: number): { raw: string; nextIndex: number } {
    let index = quoteIndex + 1;

    while (index < source.length) {
        if (source[index] === "\\") {
            index += 2;
            continue;
        }

        index += 1;

        if (source[index - 1] === '"') {
            break;
        }
    }

    return { raw: source.slice(quoteIndex, index), nextIndex: index };
}

function highlightQuoted(source: string, quoteIndex: number, interpolated: boolean): { html: string; nextIndex: number } {
    const { raw, nextIndex } = readQuoted(source, quoteIndex);
    const escaped = escapeHtml(raw);

    if (!interpolated || escaped.length < 2) {
        return { html: `<span class="c-str">${escaped}</span>`, nextIndex };
    }

    const inner = escaped.slice(1, -1).replace(
        /\{([^{}]+)\}/g,
        '<span class="c-interp">{$1}</span>',
    );

    return { html: `<span class="c-str">"${inner}"</span>`, nextIndex };
}

function nextNonWhitespace(source: string, start: number): string {
    let index = start;

    while (index < source.length && /\s/.test(source[index] ?? "")) {
        index += 1;
    }

    return source[index] ?? "";
}

function dedentLines(lines: string[]): string {
    const indents = lines
        .filter((line) => line.trim() !== "")
        .map((line) => /^ */.exec(line)?.[0].length ?? 0);
    const indent = indents.length > 0 ? Math.min(...indents) : 0;

    return lines.map((line) => line.slice(Math.min(indent, line.length))).join("\n");
}

export function extractPreviewRegion(source: string, file: string, region: string): string {
    const lines = source.split(/\r?\n/);
    const regionStart = new RegExp(`^\\s*#region\\s+${region}\\s*$`);
    const regionEnd = new RegExp(`^\\s*#endregion(?:\\s+${region})?\\s*$`);
    const start = lines.findIndex((line) => regionStart.test(line));

    if (start === -1) {
        throw new Error(`Unknown preview snippet region "${region}" in ${file}`);
    }

    const end = lines.findIndex((line, index) => index > start && regionEnd.test(line));

    if (end === -1) {
        throw new Error(`Unclosed preview snippet region "${region}" in ${file}`);
    }

    return dedentLines(lines.slice(start + 1, end)).trimEnd();
}

/** Lightweight C# tokenizer for the five landing-preview cards. */
export function highlightPreviewCode(source: string): string {
    let html = "";
    let index = 0;
    let previousSignificant = "\n";

    while (index < source.length) {
        const character = source[index] ?? "";

        if (character === "/" && source[index + 1] === "/") {
            const end = source.indexOf("\n", index);
            const nextIndex = end === -1 ? source.length : end;
            const comment = escapeHtml(source.slice(index, nextIndex));

            html += `<span class="c-comment">${comment}</span>`;
            index = nextIndex;
            continue;
        }

        if (character === "$" && source[index + 1] === '"') {
            const highlighted = highlightQuoted(source, index + 1, true);

            html += `$${highlighted.html}`;
            index = highlighted.nextIndex;
            previousSignificant = '"';
            continue;
        }

        if (character === '"') {
            const highlighted = highlightQuoted(source, index, false);

            html += highlighted.html;
            index = highlighted.nextIndex;
            previousSignificant = '"';
            continue;
        }

        if (character === "[") {
            const lineStart = source.lastIndexOf("\n", index - 1) + 1;
            const before = source.slice(lineStart, index).trim();

            if (before === "") {
                const attribute = /^[A-Za-z_][A-Za-z0-9_]*/.exec(source.slice(index + 1));

                if (attribute !== null) {
                    html += `[<span class="c-attr">${escapeHtml(attribute[0])}</span>`;
                    index += attribute[0].length + 1;
                    previousSignificant = "]";
                    continue;
                }
            }
        }

        const identifier = /^[A-Za-z_][A-Za-z0-9_]*/.exec(source.slice(index));

        if (identifier !== null) {
            const word = identifier[0];
            const next = nextNonWhitespace(source, index + word.length);
            let tokenClass = "";

            if (keywords.has(word)) {
                tokenClass = "c-kw";
            } else if (previousSignificant === ".") {
                tokenClass = next === "(" ? "c-method" : "c-field";
            } else if (/^[A-Z]/.test(word)) {
                tokenClass = next === "(" ? "c-method" : "c-type";
            } else if (types.has(word)) {
                tokenClass = "c-type";
            }

            const escapedWord = escapeHtml(word);

            html += tokenClass === "" ? escapedWord : `<span class="${tokenClass}">${escapedWord}</span>`;
            index += word.length;
            previousSignificant = word.at(-1) ?? previousSignificant;
            continue;
        }

        const number = /^\d+(?:\.\d+)?/.exec(source.slice(index));

        if (number !== null) {
            html += `<span class="c-num">${number[0]}</span>`;
            index += number[0].length;
            previousSignificant = number[0].at(-1) ?? previousSignificant;
            continue;
        }

        html += escapeHtml(character);
        index += 1;

        if (!/\s/.test(character)) {
            previousSignificant = character;
        } else if (character === "\n") {
            previousSignificant = "\n";
        }
    }

    return html;
}
