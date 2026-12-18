import {
    isTooManyRequests,
    slowDownMessage,
} from "@/features/families/problems";

export type PdfOutcome =
    | { kind: "ready"; url: string; filename: string }
    | { kind: "message"; message: string };

const genericPdfMessage = "We could not make your PDF. Please try again.";

/** Reads the file name from a Content-Disposition header, if there is one. */
export function filenameFrom(
    header: string | null,
    fallback = "portfolio.pdf",
): string {
    if (!header) return fallback;
    const star = /filename\*\s*=\s*(?:UTF-8|utf-8)''([^;]+)/.exec(header);
    if (star?.[1]) {
        try {
            return decodeURIComponent(star[1].trim());
        } catch {
            // fall through to the plain name
        }
    }
    const plain = /filename\s*=\s*(?:"([^"]+)"|([^;]+))/.exec(header);
    const name = (plain?.[1] ?? plain?.[2])?.trim();
    return name && name.length > 0 ? name : fallback;
}

/** Turns a failed PDF response into kind text. */
export function toPdfMessage(status: number, body: unknown): string {
    return isTooManyRequests(status, body)
        ? slowDownMessage
        : genericPdfMessage;
}

export { genericPdfMessage };
