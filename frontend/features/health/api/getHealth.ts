import { createApiClient } from "@/lib/apiClient";
import { isHealthResponse, toHealthView, type HealthView } from "../healthView";

/** Asks the API for its health. Never throws: any failure becomes "unreachable". */
export async function getHealthView(): Promise<HealthView> {
    try {
        const { data, error } = await createApiClient().GET("/health");
        // 503 still carries a body, so it arrives as `error`.
        const body: unknown = data ?? error;
        return toHealthView(isHealthResponse(body) ? body : null);
    } catch {
        return toHealthView(null);
    }
}
