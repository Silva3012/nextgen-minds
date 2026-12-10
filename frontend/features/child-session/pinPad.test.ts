import { describe, expect, it } from "vitest";
import { addDigit, deleteDigit, isPinComplete, pinDotsLabel } from "./pinPad";

describe("addDigit", () => {
    it("adds digits in order", () => {
        expect(addDigit(addDigit("", "4"), "8")).toBe("48");
    });
    it("stops at four digits", () => {
        expect(addDigit("4821", "7")).toBe("4821");
    });
    it("ignores keys that are not a single digit", () => {
        expect(addDigit("48", "a")).toBe("48");
        expect(addDigit("48", "12")).toBe("48");
        expect(addDigit("48", "")).toBe("48");
    });
});

describe("deleteDigit", () => {
    it("removes the last digit", () => {
        expect(deleteDigit("482")).toBe("48");
    });
    it("does nothing on an empty PIN", () => {
        expect(deleteDigit("")).toBe("");
    });
});

describe("isPinComplete / pinDotsLabel", () => {
    it("is complete at four digits only", () => {
        expect(isPinComplete("482")).toBe(false);
        expect(isPinComplete("4821")).toBe(true);
    });
    it("describes the dots", () => {
        expect(pinDotsLabel("48")).toBe("2 of 4 digits entered");
        expect(pinDotsLabel("")).toBe("0 of 4 digits entered");
    });
});
