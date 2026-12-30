/** Marks every sibling outside the modal's ancestor chain inert and returns a cleanup callback. */
export function makeBackgroundInert(element: Element): () => void {
    const inerted: HTMLElement[] = [];
    let current: Element | null = element;

    while (current !== null && current.parentElement !== null) {
        const parent: HTMLElement = current.parentElement;

        for (const child of Array.from(parent.children)) {
            if (child !== current && child instanceof HTMLElement && !child.inert) {
                child.inert = true;
                inerted.push(child);
            }
        }

        current = parent;
    }

    return () => {
        for (const elementToRestore of inerted) {
            elementToRestore.inert = false;
        }
    };
}
