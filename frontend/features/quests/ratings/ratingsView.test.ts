import { describe, expect, it } from "vitest";
import {
    commentToSend,
    counterText,
    finishedText,
    messageForCode,
    ratedText,
    starLabel,
    toRatableProject,
    toSaveOutcome,
} from "./ratingsView";

const dto = {
    questId: "q1",
    childName: "Ayo",
    questTitle: "Juice Lab",
    finishedAt: "2026-12-01T10:00:00Z",
    stars: null,
    comment: null,
};

describe("ratingsView", () => {
    it("labels stars in singular and plural", () => {
        expect(starLabel(1)).toBe("1 star");
        expect(starLabel(5)).toBe("5 stars");
    });

    it("words a rated project", () => {
        expect(ratedText("Juice Lab", 4)).toBe("You gave Juice Lab 4 stars");
    });

    it("normalises stars from string, number and null", () => {
        expect(toRatableProject({ ...dto, stars: "4" }).stars).toBe(4);
        expect(toRatableProject({ ...dto, stars: 2 }).stars).toBe(2);
        expect(toRatableProject(dto).stars).toBeNull();
        expect(toRatableProject({ ...dto, stars: 9 }).stars).toBeNull();
    });

    it("maps field codes to plain messages", () => {
        expect(messageForCode("comment", "comment_contact_details")).toBe(
            "Please leave out email addresses and links.",
        );
        expect(messageForCode("comment", "weird")).toContain("comment");
        expect(messageForCode("stars", undefined)).toBeUndefined();
    });

    it("maps save responses", () => {
        expect(toSaveOutcome(204, false, {}).kind).toBe("saved");
        expect(toSaveOutcome(400, false, { comment: "x" }).kind).toBe(
            "invalid",
        );
        expect(toSaveOutcome(400, false, {}).kind).toBe("unknown");
        expect(toSaveOutcome(404, false, {}).kind).toBe("stale");
        expect(toSaveOutcome(409, false, {}).kind).toBe("stale");
        expect(toSaveOutcome(401, false, {}).kind).toBe("signed_out");
        expect(toSaveOutcome(403, true, {}).kind).toBe("locked");
        expect(toSaveOutcome(403, false, {}).kind).toBe("unknown");
        expect(toSaveOutcome(500, false, {}).kind).toBe("unknown");
    });

    it("trims the comment and sends null when blank", () => {
        expect(commentToSend("  hi ")).toBe("hi");
        expect(commentToSend("   ")).toBeNull();
    });

    it("counts characters and formats dates", () => {
        expect(counterText("abc")).toBe("3 / 280");
        expect(finishedText("2026-12-01T10:00:00Z")).toContain("2026");
        expect(finishedText("nope")).toBe("");
    });
});
