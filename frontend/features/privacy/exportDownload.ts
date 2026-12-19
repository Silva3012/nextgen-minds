import {
    isTooManyRequests,
    slowDownMessage,
} from "@/features/families/problems";

export type ExportOutcome =
    | { kind: "ready"; url: string; filename: string }
    | { kind: "message"; message: string };

export const genericExportMessage =
    "We could not make your download. Please try again.";

export const exportFallbackName = "nextgen-minds-family.zip";

/** Turns a failed export response into kind text. Never shows the server's body. */
export function toExportMessage(status: number, body: unknown): string {
    if (isTooManyRequests(status, body)) return slowDownMessage;
    if (status === 401) return "Please sign in again, then try again.";
    if (status === 403)
        return "Only a grown-up who is signed in can download this.";
    return genericExportMessage;
}
