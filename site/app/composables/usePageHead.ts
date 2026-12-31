import { computed, toValue, type MaybeRefOrGetter } from "vue";

interface PageHeadOptions {
    title: MaybeRefOrGetter<string>;
    description: MaybeRefOrGetter<string>;
    canonicalPath?: MaybeRefOrGetter<string>;
}

export function usePageHead(options: PageHeadOptions): void {
    const base = useSiteBase();
    const canonical = computed(() => canonicalUrl(toValue(options.canonicalPath) ?? "/", base));

    useSeoMeta({
        title: () => toValue(options.title),
        description: () => toValue(options.description),
        ogTitle: () => toValue(options.title),
        ogDescription: () => toValue(options.description),
        ogUrl: canonical,
    });

    useHead(() => ({
        link: [{ rel: "canonical", href: canonical.value }],
    }));
}
