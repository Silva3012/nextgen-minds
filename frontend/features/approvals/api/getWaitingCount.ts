import { cookies } from "next/headers";
import { cache } from "react";
import { createApiClient } from "@/lib/apiClient";

/**
 * How many projects wait for the signed-in parent (for the nav badge and the home link).
 * Any failure counts as 0: a missing badge must never break the parent area.
 * Cached per request so the layout and the page share one call.
 */
export const getWaitingCount = cache(async (): Promise<number> => {
    const cookieStore = await cookies();
    try {
        const { data } = await createApiClient().GET("/approvals", {
            headers: { cookie: cookieStore.toString() },
        });
        return data?.length ?? 0;
    } catch {
        return 0;
    }
});
