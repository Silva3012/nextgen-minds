import { describe, expect, it } from "vitest";
import { filenameFrom, toPdfMessage } from "./pdfDownload";

describe("filenameFrom", () => {
    it("reads a quoted filename", () => {
        expect(
            filenameFrom('attachment; filename="Lindiwe-portfolio.pdf"'),
        ).toBe("Lindiwe-portfolio.pdf");
    });
    it("prefers the UTF-8 filename", () => {
        expect(
            filenameFrom(
                "attachment; filename=\"x.pdf\"; filename*=UTF-8''Th%C3%A9o.pdf",
            ),
        ).toBe("Théo.pdf");
    });
    it("reads an unquoted filename", () => {
        expect(filenameFrom("attachment; filename=a.pdf")).toBe("a.pdf");
    });
    it("falls back when there is no header", () => {
        expect(filenameFrom(null)).toBe("portfolio.pdf");
        expect(filenameFrom("attachment")).toBe("portfolio.pdf");
    });
});

describe("toPdfMessage", () => {
    it("asks to slow down on too_many_requests", () => {
        expect(toPdfMessage(429, { code: "too_many_requests" })).toBe(
            "Slow down a little and try again in a minute.",
        );
    });
    it("uses a generic message otherwise", () => {
        expect(toPdfMessage(500, undefined)).toMatch(/could not make/);
    });
});
