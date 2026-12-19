import { afterEach, describe, expect, it, vi } from "vitest";
import { genericExportMessage } from "../exportDownload";
import { fetchExport } from "./fetchExport";

function stubFetch(response: Response) {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(response));
}

afterEach(() => {
    vi.unstubAllGlobals();
    vi.restoreAllMocks();
});

describe("fetchExport", () => {
    it("gives back the saved file name and an address for a ZIP", async () => {
        stubFetch(
            new Response("zip-bytes", {
                status: 200,
                headers: {
                    "Content-Disposition":
                        'attachment; filename="nextgen-minds-family-2026-12-19.zip"',
                },
            }),
        );
        vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:fake");
        await expect(fetchExport()).resolves.toEqual({
            kind: "ready",
            url: "blob:fake",
            filename: "nextgen-minds-family-2026-12-19.zip",
        });
    });

    it("uses a ZIP file name when the header is missing", async () => {
        stubFetch(new Response("zip-bytes", { status: 200 }));
        vi.spyOn(URL, "createObjectURL").mockReturnValue("blob:fake");
        const outcome = await fetchExport();
        expect(outcome).toMatchObject({
            kind: "ready",
            filename: "nextgen-minds-family.zip",
        });
    });

    it("asks to slow down on 429 and never shows the body", async () => {
        stubFetch(
            Response.json(
                { code: "too_many_requests", detail: "raw" },
                { status: 429 },
            ),
        );
        const outcome = await fetchExport();
        expect(outcome).toEqual({
            kind: "message",
            message: "Slow down a little and try again in a minute.",
        });
    });

    it("gives a plain message when the error body is not JSON", async () => {
        stubFetch(new Response("<html>boom</html>", { status: 500 }));
        await expect(fetchExport()).resolves.toEqual({
            kind: "message",
            message: genericExportMessage,
        });
    });

    it("tells a child-mode refusal apart from a server error", async () => {
        stubFetch(Response.json({ code: "kid_mode_on" }, { status: 403 }));
        const outcome = await fetchExport();
        expect(outcome.kind).toBe("message");
        expect(outcome).not.toEqual({
            kind: "message",
            message: genericExportMessage,
        });
    });
});
