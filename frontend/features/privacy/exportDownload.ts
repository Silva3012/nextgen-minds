import { isTooManyRequests } from "@/features/families/problems";

export type ExportOutcome =
    | { kind: "ready"; url: string; filename: string }
    | { kind: "message"; message: string };

export const genericExportMessage =
    "We could not make your download. Please try again.";

export const exportFallbackName = "nextgen-minds-family.zip";

/** The export limit is 3 per 10 minutes, so this is the honest wait when the server gives no time. */
const exportWaitFallback = "about 10 minutes";

/** Turns a Retry-After header (seconds) into "about 10 minutes". Falls back to the 10-minute limit. */
export function exportWaitText(retryAfter: string | null | undefined): string {
    const seconds = Number(retryAfter);
    if (!retryAfter || !Number.isFinite(seconds) || seconds <= 0)
        return exportWaitFallback;
    const minutes = Math.ceil(seconds / 60);
    return minutes === 1 ? "about a minute" : `about ${minutes} minutes`;
}

/** Turns a failed export response into kind text. Never shows the server's body. */
export function toExportMessage(
    status: number,
    body: unknown,
    retryAfter?: string | null,
): string {
    if (isTooManyRequests(status, body))
        return `You have made a few downloads already. Please try again in ${exportWaitText(retryAfter)}.`;
    if (status === 401) return "Please sign in again, then try again.";
    if (status === 403)
        return "Only a grown-up who is signed in can download this.";
    return genericExportMessage;
}
