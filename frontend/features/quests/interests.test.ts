import { describe, expect, it } from "vitest";
import {
    canGenerate,
    joinLabels,
    pickVisible,
    surpriseMe,
    timeSummary,
    toggleInterest,
    type Interest,
} from "./interests";

const all: Interest[] = Array.from({ length: 24 }, (_, i) => ({
    key: `k${i}`,
    label: `Label ${i}`,
}));
const keysOf = (items: readonly Interest[]) => items.map((i) => i.key);

/** A small repeatable random source (mulberry32). */
function seeded(seed: number) {
    let a = seed;
    return () => {
        a = (a + 0x6d2b79f5) | 0;
        let t = Math.imul(a ^ (a >>> 15), 1 | a);
        t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
        return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
    };
}

describe("pickVisible", () => {
    it("shows eight different interests", () => {
        for (let seed = 1; seed <= 50; seed++) {
            const shown = pickVisible(all, [], [], seeded(seed));
            expect(shown).toHaveLength(8);
            expect(new Set(shown).size).toBe(8);
            expect(shown.every((k) => keysOf(all).includes(k))).toBe(true);
        }
    });

    it("keeps picked interests on screen", () => {
        for (let seed = 1; seed <= 50; seed++) {
            const shown = pickVisible(
                all,
                ["k3", "k20"],
                ["k0", "k1"],
                seeded(seed),
            );
            expect(shown.slice(0, 2)).toEqual(["k3", "k20"]);
            expect(new Set(shown).size).toBe(8);
        }
    });

    it("prefers interests that were not shown last time", () => {
        const previous = keysOf(all).slice(0, 8);
        for (let seed = 1; seed <= 50; seed++) {
            const shown = pickVisible(all, [], previous, seeded(seed));
            expect(shown.some((k) => previous.includes(k))).toBe(false);
        }
    });

    it("never repeats the previous screen while shuffling", () => {
        const random = seeded(7);
        let shown: string[] = [];
        for (let i = 0; i < 10; i++) {
            const next = pickVisible(all, [], shown, random);
            expect(next.some((k) => shown.includes(k))).toBe(false);
            shown = next;
        }
    });

    it("falls back to shown ones when too few are unseen", () => {
        const previous = keysOf(all).slice(0, 20);
        const shown = pickVisible(all, [], previous, seeded(3));
        expect(shown).toHaveLength(8);
        expect(new Set(shown).size).toBe(8);
        expect(shown.filter((k) => !previous.includes(k))).toHaveLength(4);
    });

    it("ignores picked keys that are not in the list", () => {
        const shown = pickVisible(all, ["nope"], [], seeded(2));
        expect(shown).not.toContain("nope");
        expect(shown).toHaveLength(8);
    });

    it("shows everything when there are eight or fewer", () => {
        const few = all.slice(0, 5);
        expect(pickVisible(few, [], [], seeded(1))).toEqual(keysOf(few));
        expect(pickVisible([], [], [], seeded(1))).toEqual([]);
    });
});

describe("surpriseMe", () => {
    it("gives two different interests", () => {
        for (let seed = 1; seed <= 50; seed++) {
            const keys = surpriseMe(all, seeded(seed));
            expect(keys).toHaveLength(2);
            expect(new Set(keys).size).toBe(2);
        }
    });

    it("gives what exists when there are fewer than two", () => {
        expect(surpriseMe(all.slice(0, 1), seeded(1))).toEqual(["k0"]);
        expect(surpriseMe([], seeded(1))).toEqual([]);
    });
});

describe("joinLabels", () => {
    it("names the picks", () => {
        expect(joinLabels(all, ["k1", "k2"])).toBe("Label 1 and Label 2");
    });
});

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
