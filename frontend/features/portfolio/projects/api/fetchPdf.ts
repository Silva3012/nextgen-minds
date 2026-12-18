import { filenameFrom, toPdfMessage, type PdfOutcome } from "../pdfDownload";

/** Fetches a portfolio PDF. Expected failures come back as a message; only network failures throw. */
export async function fetchPdf(href: string): Promise<PdfOutcome> {
    const response = await fetch(href, { credentials: "same-origin" });
    if (response.ok) {
        const blob = await response.blob();
        return {
            kind: "ready",
            url: URL.createObjectURL(blob),
            filename: filenameFrom(response.headers.get("Content-Disposition")),
        };
    }
    let body: unknown;
    try {
        body = await response.json();
    } catch {
        body = undefined;
    }
    return { kind: "message", message: toPdfMessage(response.status, body) };
}
