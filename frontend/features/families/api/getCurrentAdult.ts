import { cookies } from "next/headers";
import { cache } from "react";
import { createApiClient } from "@/lib/apiClient";

/** Must match the API's cookie name (FamiliesModule). */
const ADULT_COOKIE = "ngm.adult";

/**
 * Asks the API who is signed in, forwarding the browser's cookie.
 * Returns null when there is no sign-in cookie (no API call, so public pages work while the API sleeps)
 * or the API answers 401. Other failures throw, so the error page shows.
 * Cached per request so the layout and the page share one call.
 */
export const getCurrentAdult = cache(async () => {
    const cookieStore = await cookies();
    if (!cookieStore.has(ADULT_COOKIE)) return null;
    const cookieHeader = cookieStore.toString();
    const { data, response } = await createApiClient().GET("/auth/me", {
        headers: { cookie: cookieHeader },
    });
    if (response.status === 401) return null;
    if (!data) throw new Error(`/auth/me failed with ${response.status}`);
    return data;
});
