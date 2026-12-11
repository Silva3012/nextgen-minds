import { cookies } from "next/headers";
import { cache } from "react";
import { createApiClient } from "@/lib/apiClient";
import type { components } from "@/lib/api/schema";
import { toAdultLock } from "../problems";

/** Must match the API's cookie name (FamiliesModule). */
const ADULT_COOKIE = "ngm.adult";

type CurrentAdult = components["schemas"]["AdultSession"];

/** Who is at the keyboard, as far as the adult endpoints can tell. */
export type AdultState =
    | { status: "signed-out" }
    | { status: "child-session" }
    | { status: "kid-mode" }
    | { status: "adult"; adult: CurrentAdult };

/**
 * Asks the API who is signed in, forwarding the browser's cookie.
 * `signed-out`: no sign-in cookie (no API call, so public pages work while the API sleeps) or a 401.
 * `child-session`: an adult is signed in but a child session is active (403 `child_session_active`).
 * `kid-mode`: an adult is signed in but this browser is in kid mode (403 `kid_mode_on`).
 * Other failures throw, so the error page shows.
 * Cached per request so the layout and the page share one call.
 */
export const getAdultState = cache(async (): Promise<AdultState> => {
    const cookieStore = await cookies();
    if (!cookieStore.has(ADULT_COOKIE)) return { status: "signed-out" };
    const { data, response, error } = await createApiClient().GET("/auth/me", {
        headers: { cookie: cookieStore.toString() },
    });
    if (response.status === 401) return { status: "signed-out" };
    const lock = toAdultLock(response.status, error);
    if (lock) return { status: lock };
    if (!data) throw new Error(`/auth/me failed with ${response.status}`);
    return { status: "adult", adult: data };
});

/** The signed-in adult, or null (signed out, or locked by a child session or kid mode). */
export async function getCurrentAdult(): Promise<CurrentAdult | null> {
    const state = await getAdultState();
    return state.status === "adult" ? state.adult : null;
}
