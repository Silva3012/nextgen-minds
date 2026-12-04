import createClient from "openapi-fetch";
import type { paths } from "@/lib/api/schema";

const defaultBaseUrl = "http://localhost:5100";

/**
 * Typed API client for server-side use. Kept outside `lib/api/` so that folder
 * stays 100% generated. The base URL is read at call time (not import time) so
 * it follows the runtime environment.
 */
export function createApiClient() {
    return createClient<paths>({
        baseUrl: process.env.API_BASE_URL ?? defaultBaseUrl,
        cache: "no-store",
    });
}
