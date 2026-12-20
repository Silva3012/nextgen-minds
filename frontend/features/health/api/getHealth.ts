import { createApiClient } from "@/lib/apiClient";
import { isHealthResponse, toHealthView, type HealthView } from "../healthView";

/**
 * How long one health answer is shared between visitors. The landing page shows it to everyone, so without this every
 * visit would wake the API and its database. Only healthy answers are kept; a 503 or a failure is asked again next time.
 */
const shareHealthForSeconds = 60;

/** Asks the API for its health. Never throws: any failure becomes "unreachable". */
export async function getHealthView(): Promise<HealthView> {
    try {
        const { data, error } = await createApiClient({
            shareForSeconds: shareHealthForSeconds,
        }).GET("/health");
        // 503 still carries a body, so it arrives as `error`.
        const body: unknown = data ?? error;
        return toHealthView(isHealthResponse(body) ? body : null);
    } catch {
        return toHealthView(null);
    }
}
