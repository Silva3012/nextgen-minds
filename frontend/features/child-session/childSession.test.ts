import { describe, expect, it } from "vitest";
import { childLoginMessage, toChildLoginError } from "./childSession";

describe("toChildLoginError", () => {
    it("reads attemptsLeft from a wrong PIN", () => {
        expect(
            toChildLoginError(401, { code: "wrong_pin", attemptsLeft: 3 }),
        ).toEqual({ kind: "wrong_pin", attemptsLeft: 3 });
    });
    it("ignores a bad attemptsLeft", () => {
        expect(
            toChildLoginError(401, { code: "wrong_pin", attemptsLeft: "3" }),
        ).toEqual({ kind: "wrong_pin", attemptsLeft: undefined });
    });
    it("maps 423 to locked", () => {
        expect(
            toChildLoginError(423, {
                code: "pin_locked",
                lockedUntil: "2026-12-10T16:00:00Z",
            }),
        ).toEqual({ kind: "pin_locked" });
    });
    it("maps a missing child, a missing adult and the rest", () => {
        expect(toChildLoginError(404, { code: "child_not_found" }).kind).toBe(
            "child_not_found",
        );
        expect(toChildLoginError(401, undefined).kind).toBe("signed_out");
        expect(toChildLoginError(500, null).kind).toBe("unknown");
    });
});

describe("childLoginMessage", () => {
    it("says how many tries are left", () => {
        expect(childLoginMessage({ kind: "wrong_pin", attemptsLeft: 4 })).toBe(
            "That PIN is not right. 4 tries left.",
        );
        expect(childLoginMessage({ kind: "wrong_pin", attemptsLeft: 1 })).toBe(
            "That PIN is not right. 1 try left.",
        );
    });
    it("tells a locked child to take a break", () => {
        expect(childLoginMessage({ kind: "pin_locked" })).toBe(
            "Too many tries. Take a break and try again in 10 minutes.",
        );
    });
});

describe("too_many_requests on PIN login", () => {
    it("is a slow-down message, not the lockout", () => {
        const error = toChildLoginError(429, { code: "too_many_requests" });
        expect(error).toEqual({ kind: "too_many_requests" });
        expect(childLoginMessage(error)).toBe(
            "Slow down a little and try again in a minute.",
        );
        expect(childLoginMessage(error)).not.toBe(
            childLoginMessage({ kind: "pin_locked" }),
        );
    });
});
