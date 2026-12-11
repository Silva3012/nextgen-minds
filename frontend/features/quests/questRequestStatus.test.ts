import { describe, expect, it } from "vitest";
import {
    POLL_INTERVAL_MS,
    pollInterval,
    toStatusView,
    type StatusOutcome,
} from "./questRequestStatus";

function found(
    status: "Queued" | "Generating" | "Ready" | "Failed",
    failureMessage: string | null = null,
): StatusOutcome {
    return {
        kind: "found",
        request: {
            id: "1",
            status,
            questId: status === "Ready" ? "q" : null,
            failureMessage,
        },
    };
}

describe("pollInterval", () => {
    it("keeps polling while queued or generating", () => {
        expect(pollInterval(found("Queued"))).toBe(POLL_INTERVAL_MS);
        expect(pollInterval(found("Generating"))).toBe(POLL_INTERVAL_MS);
    });

    it("stops on ready, failed, not found and signed out", () => {
        expect(pollInterval(found("Ready"))).toBe(false);
        expect(pollInterval(found("Failed"))).toBe(false);
        expect(pollInterval({ kind: "not_found" })).toBe(false);
        expect(pollInterval({ kind: "signed_out" })).toBe(false);
    });

    it("polls before the first answer", () => {
        expect(pollInterval(undefined)).toBe(POLL_INTERVAL_MS);
    });
});

describe("toStatusView", () => {
    it("maps each status to a view", () => {
        expect(toStatusView(undefined)).toEqual({ kind: "loading" });
        expect(toStatusView(found("Queued"))).toEqual({ kind: "making" });
        expect(toStatusView(found("Generating"))).toEqual({ kind: "making" });
        expect(toStatusView(found("Ready"))).toEqual({ kind: "ready" });
        expect(toStatusView({ kind: "not_found" })).toEqual({
            kind: "not_found",
        });
    });

    it("shows the failure message, or a kind fallback", () => {
        expect(toStatusView(found("Failed", "Oh no."))).toEqual({
            kind: "failed",
            message: "Oh no.",
        });
        expect(toStatusView(found("Failed"))).toMatchObject({
            kind: "failed",
            message: expect.stringContaining("try again"),
        });
    });
});
