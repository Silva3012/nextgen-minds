import { cookies } from "next/headers";
import { cache } from "react";
import { createApiClient } from "@/lib/apiClient";

/**
 * Asks the API who is signed in, forwarding the browser's cookie.
 * Returns null when nobody is (401). Other failures throw, so the error page shows.
 * Cached per request so the layout and the page share one call.
 */
export const getCurrentAdult = cache(async () => {
    const cookieHeader = (await cookies()).toString();
    const { data, response } = await createApiClient().GET("/auth/me", {
        headers: { cookie: cookieHeader },
    });
    if (response.status === 401) return null;
    if (!data) throw new Error(`/auth/me failed with ${response.status}`);
    return data;
});
