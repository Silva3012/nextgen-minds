import createClient from "openapi-fetch";
import type { paths } from "@/lib/api/schema";

const defaultBaseUrl = "http://localhost:5100";

type ApiClientOptions = {
    /**
     * Share successful answers between all visitors for this many seconds (Next.js data cache).
     * Only for answers that hold no family or child data, such as `/health`. Left out: nothing is cached.
     */
    shareForSeconds?: number;
};

/**
 * Typed API client for server-side use. Kept outside `lib/api/` so that folder
 * stays 100% generated. The base URL is read at call time (not import time) so
 * it follows the runtime environment.
 */
export function createApiClient({ shareForSeconds }: ApiClientOptions = {}) {
    const baseUrl = process.env.API_BASE_URL ?? defaultBaseUrl;
    if (shareForSeconds === undefined)
        return createClient<paths>({ baseUrl, cache: "no-store" });
    return createClient<paths>({
        baseUrl,
        // `next` is dropped by `new Request`, so it goes on the fetch call itself.
        fetch: (request: Request) =>
            fetch(request, { next: { revalidate: shareForSeconds } }),
    });
}
