import { describe, expect, it } from "vitest";
import { canGenerate, timeSummary, toggleInterest } from "./interests";

describe("toggleInterest", () => {
    it("adds an interest", () => {
        expect(toggleInterest(["music"], "food")).toEqual({
            selected: ["music", "food"],
            blocked: false,
        });
    });

    it("removes a picked interest", () => {
        expect(toggleInterest(["music", "food"], "music")).toEqual({
            selected: ["food"],
            blocked: false,
        });
    });

    it("ignores a fourth pick and says it was blocked", () => {
        const three = ["music", "food", "space"];
        expect(toggleInterest(three, "nature")).toEqual({
            selected: three,
            blocked: true,
        });
    });

    it("still lets a child unpick when three are picked", () => {
        const result = toggleInterest(["music", "food", "space"], "food");
        expect(result.selected).toEqual(["music", "space"]);
        expect(result.blocked).toBe(false);
    });
});

describe("canGenerate", () => {
    it("needs an interest or some noticed text", () => {
        expect(canGenerate([], "")).toBe(false);
        expect(canGenerate([], "   ")).toBe(false);
        expect(canGenerate(["music"], "")).toBe(true);
        expect(canGenerate([], "The bus is late")).toBe(true);
    });
});

describe("timeSummary", () => {
    it("reads like the design", () => {
        expect(timeSummary(6, 45)).toBe("6 sessions · about 45 minutes each");
    });
});
