<script setup lang="ts">
interface Props {
    file: string;
    region?: string;
    title?: string;
    filename?: string;
}

const props = defineProps<Props>();

const rawSnippets = import.meta.glob<string>(
    [
        "../../../snippets/Concepts/*.cs",
        "../../../snippets/Cookbook/*.cs",
        "../../../snippets/Hosting/*.cs",
        "../../../snippets/Quickstart/*.cs",
    ],
    {
        query: "?raw",
        import: "default",
        eager: true,
    },
);

const RegionStartPattern = /^\s*#region\s+(\S+)\s*$/;
const RegionEndPattern = /^\s*#endregion(?:\s+(\S+))?\s*$/;

function extractRegion(source: string, file: string, region: string): string {
    const lines = source.split(/\r?\n/);
    const start = lines.findIndex((line) => RegionStartPattern.exec(line)?.[1] === region);

    if (start === -1) {
        throw new Error(`Unknown snippet region "${region}" in ${file}`);
    }

    const end = lines.findIndex((line, index) => {
        if (index <= start) {
            return false;
        }

        const match = RegionEndPattern.exec(line);

        return match !== null && (match[1] === undefined || match[1] === region);
    });

    if (end === -1) {
        throw new Error(`Unclosed snippet region "${region}" in ${file}`);
    }

    const regionLines = lines.slice(start + 1, end);
    const indents = regionLines
        .filter((line) => line.trim() !== "")
        .map((line) => /^ */.exec(line)?.[0].length ?? 0);
    const indent = indents.length > 0 ? Math.min(...indents) : 0;

    return regionLines
        .map((line) => line.slice(Math.min(indent, line.length)))
        .join("\n")
        .trimEnd();
}

function stripRegionDirectives(source: string): string {
    return source
        .split(/\r?\n/)
        .filter((line) => !RegionStartPattern.test(line) && !RegionEndPattern.test(line))
        .join("\n")
        .trimEnd();
}

function snippetSource(file: string, region: string | undefined): string {
    for (const [path, source] of Object.entries(rawSnippets)) {
        if (path.endsWith(`/${file}`)) {
            const trimmed = source.trimEnd();

            return region === undefined ? stripRegionDirectives(trimmed) : extractRegion(trimmed, file, region);
        }
    }

    throw new Error(`Unknown documentation snippet: ${file}`);
}

const source = computed(() => snippetSource(props.file, props.region));
</script>

<template>
    <CodeBlock :code="source" :title="props.title" :filename="props.filename" lang="csharp" />
</template>
