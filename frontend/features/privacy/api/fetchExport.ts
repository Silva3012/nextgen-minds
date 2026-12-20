import { filenameFrom } from "@/features/portfolio/projects/pdfDownload";
import {
    exportFallbackName,
    toExportMessage,
    type ExportOutcome,
} from "../exportDownload";

/**
 * Fetches the family ZIP. Expected failures come back as a message; only
 * network failures throw. The ZIP is held as a Blob until it is saved.
 */
export async function fetchExport(
    href = "/api/families/me/export",
): Promise<ExportOutcome> {
    const response = await fetch(href, { credentials: "same-origin" });
    if (response.ok) {
        const blob = await response.blob();
        return {
            kind: "ready",
            url: URL.createObjectURL(blob),
            filename: filenameFrom(
                response.headers.get("Content-Disposition"),
                exportFallbackName,
            ),
        };
    }
    let body: unknown;
    try {
        body = await response.json();
    } catch {
        body = undefined;
    }
    return {
        kind: "message",
        message: toExportMessage(
            response.status,
            body,
            response.headers.get("Retry-After"),
        ),
    };
}
