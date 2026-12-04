import { describe, expect, it } from "vitest";
import { isHealthResponse, toHealthView } from "./healthView";

describe("toHealthView", () => {
    it("returns healthy when the API and database are healthy", () => {
        expect(
            toHealthView({
                status: "Healthy",
                version: "1.2.3",
                database: "Healthy",
            }),
        ).toEqual({
            kind: "healthy",
            version: "1.2.3",
            database: "Healthy",
        });
    });

    it("returns unhealthy when the database is down", () => {
        expect(
            toHealthView({
                status: "Unhealthy",
                version: "1.2.3",
                database: "Unhealthy",
            }),
        ).toEqual({
            kind: "unhealthy",
            version: "1.2.3",
            database: "Unhealthy",
        });
    });

    it("returns unhealthy when only the status is unhealthy", () => {
        expect(
            toHealthView({
                status: "Unhealthy",
                version: "1",
                database: "Healthy",
            }).kind,
        ).toBe("unhealthy");
    });

    it("returns unreachable when there is no response", () => {
        expect(toHealthView(null)).toEqual({ kind: "unreachable" });
    });
});

describe("isHealthResponse", () => {
    it("accepts the contract shape", () => {
        expect(
            isHealthResponse({
                status: "Healthy",
                version: "1",
                database: "Healthy",
            }),
        ).toBe(true);
    });

    it.each([
        null,
        undefined,
        "oops",
        {},
        { status: "Healthy", version: 1, database: "Healthy" },
    ])("rejects %j", (value) => {
        expect(isHealthResponse(value)).toBe(false);
    });
});
