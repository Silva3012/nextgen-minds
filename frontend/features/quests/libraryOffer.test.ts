import { describe, expect, it } from "vitest";
import {
    offerInterestsText,
    offerMissionsText,
    offerTimeText,
    type LibraryOffer,
} from "./libraryOffer";

function offer(over: Partial<LibraryOffer> = {}): LibraryOffer {
    return {
        libraryQuestId: "5b1f0a52-6d0d-4a54-9c3e-2f3c1a0b7d11",
        title: "Fruit boat race",
        interests: ["Music", "Food"],
        sessions: 6,
        minutesPerSession: 45,
        missionCount: 5,
        ...over,
    };
}

describe("library offer text", () => {
    it("joins interests with a plus", () => {
        expect(offerInterestsText(offer())).toBe("Music + Food");
    });

    it("says sessions and minutes, even when the API sends strings", () => {
        expect(offerTimeText(offer())).toBe(
            "6 sessions · about 45 minutes each",
        );
        expect(
            offerTimeText(offer({ sessions: "4", minutesPerSession: "30" })),
        ).toBe("4 sessions · about 30 minutes each");
    });

    it("counts missions", () => {
        expect(offerMissionsText(offer())).toBe("5 missions");
        expect(offerMissionsText(offer({ missionCount: "1" }))).toBe(
            "1 mission",
        );
    });
});
