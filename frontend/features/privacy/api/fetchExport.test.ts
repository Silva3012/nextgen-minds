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

    it("says how long to wait on 429 from Retry-After and never shows the body", async () => {
        stubFetch(
            Response.json(
                { code: "too_many_requests", detail: "raw" },
                { status: 429, headers: { "Retry-After": "600" } },
            ),
        );
        const outcome = await fetchExport();
        expect(outcome).toEqual({
            kind: "message",
            message:
                "You have made a few downloads already. Please try again in about 10 minutes.",
        });
    });

    it("says about 10 minutes on 429 when Retry-After is missing or odd", async () => {
        for (const headers of [undefined, { "Retry-After": "soon" }]) {
            stubFetch(
                Response.json(
                    { code: "too_many_requests" },
                    { status: 429, headers },
                ),
            );
            const outcome = await fetchExport();
            expect(outcome).toMatchObject({
                message: expect.stringContaining("in about 10 minutes."),
            });
        }
    });

    it("rounds a short Retry-After up to whole minutes", async () => {
        stubFetch(
            Response.json(
                { code: "too_many_requests" },
                { status: 429, headers: { "Retry-After": "61" } },
            ),
        );
        await expect(fetchExport()).resolves.toMatchObject({
            message: expect.stringContaining("in about 2 minutes."),
        });
    });

    it("asks to sign in again on 401 family_gone and never shows the body", async () => {
        stubFetch(
            Response.json(
                { code: "family_gone", detail: "raw" },
                { status: 401 },
            ),
        );
        await expect(fetchExport()).resolves.toEqual({
            kind: "message",
            message: "Please sign in again, then try again.",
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
