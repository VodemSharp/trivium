export function useSiteBase(): string {
    return useRuntimeConfig().app.baseURL;
}

export function useWithBase(): (path?: string) => string {
    const base = useSiteBase();

    return (path = "") => withBase(path, base);
}
