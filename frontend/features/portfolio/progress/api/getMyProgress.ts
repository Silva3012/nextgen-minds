import { cookies } from "next/headers";
import { createApiClient } from "@/lib/apiClient";
import type { ProgressView } from "../progressView";

/**
 * The signed-in child's levels and badges for Home, or null.
 * Any failure counts as "nothing to show": Home must never break because of these cards.
 */
export async function getMyProgress(): Promise<ProgressView | null> {
    try {
        const cookieStore = await cookies();
        const { data } = await createApiClient().GET("/me/progress", {
            headers: { cookie: cookieStore.toString() },
        });
        return data ?? null;
    } catch {
        return null;
    }
}
