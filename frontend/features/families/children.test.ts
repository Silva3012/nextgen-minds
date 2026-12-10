import { describe, expect, it } from "vitest";
import {
    checkChildForm,
    checkPinPair,
    isValidPin,
    toAddChildErrors,
    toSetPinErrors,
} from "./children";

const good = {
    displayName: "Lwazi",
    avatar: "create",
    ageBand: "9-10",
    pin: "4821",
    confirmPin: "4821",
};

describe("isValidPin", () => {
    it("accepts exactly four digits", () => {
        expect(isValidPin("4821")).toBe(true);
        expect(isValidPin("482")).toBe(false);
        expect(isValidPin("48211")).toBe(false);
        expect(isValidPin("48a1")).toBe(false);
    });
});

describe("checkChildForm", () => {
    it("has no errors for a good form", () => {
        expect(checkChildForm(good).fields).toEqual({});
    });
    it("flags a PIN mismatch on the confirm box", () => {
        expect(checkChildForm({ ...good, confirmPin: "4822" }).fields).toEqual({
            confirmPin: "The two PINs are not the same.",
        });
    });
    it("flags a blank or too long name and missing choices", () => {
        const errors = checkChildForm({
            ...good,
            displayName: "   ",
            avatar: "",
            ageBand: "",
        }).fields;
        expect(errors.displayName).toBeDefined();
        expect(errors.avatar).toBeDefined();
        expect(errors.ageBand).toBeDefined();
        expect(
            checkChildForm({ ...good, displayName: "x".repeat(31) }).fields
                .displayName,
        ).toBeDefined();
    });
});

describe("toAddChildErrors", () => {
    it("puts a taken name on the name field", () => {
        const e = toAddChildErrors(409, { code: "child_name_taken" });
        expect(e.fields.displayName).toBeDefined();
        expect(e.form).toBeUndefined();
    });
    it("puts the child limit on the form", () => {
        expect(
            toAddChildErrors(409, { code: "child_limit_reached" }).form,
        ).toMatch(/6/);
    });
    it("shows the plain easy PIN message from the error list", () => {
        const e = toAddChildErrors(400, {
            errors: { pin: ["Pick a PIN that is harder to guess."] },
            fieldCodes: { pin: "pin_too_easy" },
        });
        expect(e.fields.pin).toBe("Pick a PIN that is harder to guess.");
    });
    it("falls back to a plain easy PIN message when only the code is sent", () => {
        const e = toAddChildErrors(400, {
            errors: {},
            fieldCodes: { pin: "pin_too_easy" },
        });
        expect(e.fields.pin).toBe("Pick a PIN that is harder to guess.");
    });
    it("maps other field errors case-insensitively", () => {
        const e = toAddChildErrors(400, {
            errors: { DisplayName: ["Too long"] },
        });
        expect(e.fields.displayName).toBe("Too long");
    });
    it("falls back to a form message", () => {
        expect(toAddChildErrors(500, null).form).toBeDefined();
    });
});

describe("checkPinPair", () => {
    it("accepts a matching four-digit pair", () => {
        expect(checkPinPair("4821", "4821")).toEqual({});
    });
    it("flags a short PIN and a mismatch", () => {
        expect(checkPinPair("48", "48")).toEqual({
            pin: "The PIN must be 4 digits.",
        });
        expect(checkPinPair("4821", "4822")).toEqual({
            confirmPin: "The two PINs are not the same.",
        });
    });
});

describe("toSetPinErrors", () => {
    it("explains a missing child", () => {
        expect(toSetPinErrors(404, { code: "child_not_found" }).form).toBe(
            "We could not find this child. Refresh the page.",
        );
    });
    it("maps an easy PIN from fieldCodes", () => {
        expect(
            toSetPinErrors(400, {
                errors: { pin: ["x"] },
                fieldCodes: { pin: "pin_too_easy" },
            }).fields.pin,
        ).toBe("x");
        expect(
            toSetPinErrors(400, {
                errors: {},
                fieldCodes: { pin: "pin_too_easy" },
            }).fields.pin,
        ).toBe("Pick a PIN that is harder to guess.");
    });
});
