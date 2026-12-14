import { cookies } from "next/headers";
import { createApiClient } from "@/lib/apiClient";
import type { AssignmentView } from "../missionView";

/**
 * The child's current project for Home, or null. 204 means nothing is current.
 * Any failure counts as "no current project": Home must never break because of this card.
 */
export async function getCurrentAssignment(): Promise<AssignmentView | null> {
    try {
        const cookieStore = await cookies();
        const { data, response } = await createApiClient().GET(
            "/assignments/current",
            { headers: { cookie: cookieStore.toString() } },
        );
        return response.status === 200 && data ? data : null;
    } catch {
        return null;
    }
}
