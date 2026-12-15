import { cookies } from "next/headers";
import { cache } from "react";
import { createApiClient } from "@/lib/apiClient";

/**
 * How many finished missions wait for the signed-in parent to check (for the nav badge).
 * Any failure counts as 0: a missing badge must never break the parent area.
 * Cached per request so the layout and a page share one call.
 */
export const getCheckWorkCount = cache(async (): Promise<number> => {
    const cookieStore = await cookies();
    try {
        const { data } = await createApiClient().GET(
            "/parent/check-work/count",
            { headers: { cookie: cookieStore.toString() } },
        );
        return data ? Number(data.count) : 0;
    } catch {
        return 0;
    }
});
