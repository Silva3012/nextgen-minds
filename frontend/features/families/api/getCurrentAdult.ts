import { cookies } from "next/headers";
import { cache } from "react";
import { createApiClient } from "@/lib/apiClient";
import type { components } from "@/lib/api/schema";
import { problemCode } from "../problems";

/** Must match the API's cookie name (FamiliesModule). */
const ADULT_COOKIE = "ngm.adult";

type CurrentAdult = components["schemas"]["AdultSession"];

/** Who is at the keyboard, as far as the adult endpoints can tell. */
export type AdultState =
    | { status: "signed-out" }
    | { status: "child-session" }
    | { status: "adult"; adult: CurrentAdult };

/**
 * Asks the API who is signed in, forwarding the browser's cookie.
 * `signed-out`: no sign-in cookie (no API call, so public pages work while the API sleeps) or a 401.
 * `child-session`: an adult is signed in but a child session is active (403 `child_session_active`).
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
    if (
        response.status === 403 &&
        problemCode(error) === "child_session_active"
    )
        return { status: "child-session" };
    if (!data) throw new Error(`/auth/me failed with ${response.status}`);
    return { status: "adult", adult: data };
});

/** The signed-in adult, or null (signed out, or a child session is active). */
export async function getCurrentAdult(): Promise<CurrentAdult | null> {
    const state = await getAdultState();
    return state.status === "adult" ? state.adult : null;
}
