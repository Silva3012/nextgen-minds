import { describe, expect, it } from "vitest";
import {
    canDelete,
    genericDeleteMessage,
    lockedOutMessage,
    toDeleteErrors,
} from "./deleteFamily";

describe("canDelete", () => {
    it("is false until both fields have something", () => {
        expect(canDelete("", "")).toBe(false);
        expect(canDelete("secret", "")).toBe(false);
        expect(canDelete("", "DELETE")).toBe(false);
        expect(canDelete("secret", "   ")).toBe(false);
    });
    it("is true when both are filled, even if the word is wrong (the server judges it)", () => {
        expect(canDelete("secret", "DELETE")).toBe(true);
        expect(canDelete("secret", "delete")).toBe(true);
    });
});

describe("toDeleteErrors", () => {
    it("maps a wrong password to the password field", () => {
        const result = toDeleteErrors(400, {
            fieldCodes: { password: "password_incorrect" },
        });
        expect(result.fields.password).toMatch(/not right/);
        expect(result.fields.confirmation).toBeUndefined();
        expect(result.form).toBeUndefined();
    });
    it("maps a wrong word to the confirmation field", () => {
        const result = toDeleteErrors(400, {
            fieldCodes: { confirmation: "confirmation_mismatch" },
        });
        expect(result.fields.confirmation).toMatch(/DELETE/);
        expect(result.fields.password).toBeUndefined();
    });
    it("shows both field messages when both are wrong", () => {
        const result = toDeleteErrors(400, {
            fieldCodes: {
                Password: "password_incorrect",
                Confirmation: "confirmation_mismatch",
            },
        });
        expect(result.fields.password).toBeDefined();
        expect(result.fields.confirmation).toBeDefined();
    });
    it("explains a lockout kindly", () => {
        expect(toDeleteErrors(423, { code: "locked_out" }).form).toBe(
            lockedOutMessage,
        );
    });
    it("asks to slow down on too_many_requests", () => {
        expect(toDeleteErrors(429, { code: "too_many_requests" }).form).toBe(
            "Slow down a little and try again in a minute.",
        );
    });
    it("falls back to a plain message for anything else", () => {
        expect(toDeleteErrors(500, undefined).form).toBe(genericDeleteMessage);
        expect(toDeleteErrors(400, { fieldCodes: { x: "y" } }).form).toBe(
            genericDeleteMessage,
        );
    });
});
