import { QueryClient } from "@tanstack/react-query";

/**
 * How long fetched data counts as fresh. Inside this window, opening a page again or coming back to the tab
 * shows what we already have instead of asking the API again. Saving something still refreshes at once,
 * because every mutation invalidates the queries it changes. Hooks that poll or hold short-lived links
 * (request status, evidence, check work) set their own timing.
 */
export const defaultStaleTimeMs = 30 * 1000;

/** The browser's query client. One per browser session (see `Providers`). */
export function createQueryClient() {
    return new QueryClient({
        defaultOptions: { queries: { staleTime: defaultStaleTimeMs } },
    });
}
