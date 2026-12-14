import { describe, expect, it } from "vitest";
import { fitWithin } from "./imageResize";

describe("fitWithin", () => {
    it("leaves a small photo alone", () => {
        expect(fitWithin(800, 600)).toEqual({ width: 800, height: 600 });
    });

    it("scales a wide photo to 1600 on the long side", () => {
        expect(fitWithin(4000, 3000)).toEqual({ width: 1600, height: 1200 });
    });

    it("scales a tall photo to 1600 on the long side", () => {
        expect(fitWithin(3000, 4000)).toEqual({ width: 1200, height: 1600 });
    });

    it("keeps a photo that is exactly 1600", () => {
        expect(fitWithin(1600, 900)).toEqual({ width: 1600, height: 900 });
    });

    it("never makes a side zero", () => {
        expect(fitWithin(16000, 2)).toEqual({ width: 1600, height: 1 });
    });

    it("uses the limit it is given", () => {
        expect(fitWithin(2400, 1200, 1200)).toEqual({
            width: 1200,
            height: 600,
        });
    });
});
