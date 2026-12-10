import { cookies } from "next/headers";
import { cache } from "react";
import { createApiClient } from "@/lib/apiClient";

/** Must match the API's cookie name (FamiliesModule). */
const CHILD_COOKIE = "ngm.child";

/**
 * The active child session, or null when there is none (no child cookie: no API call; or a 401).
 * Other failures throw, so the error page shows. Cached per request.
 */
export const getChildSession = cache(async () => {
    const cookieStore = await cookies();
    if (!cookieStore.has(CHILD_COOKIE)) return null;
    const { data, response } = await createApiClient().GET(
        "/auth/child-session",
        { headers: { cookie: cookieStore.toString() } },
    );
    if (response.status === 401) return null;
    if (!data)
        throw new Error(`/auth/child-session failed with ${response.status}`);
    return data;
});
