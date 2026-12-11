import { describe, expect, it } from "vitest";
import {
    actionState,
    adultHelpItems,
    costText,
    headerText,
    materialsText,
    needText,
    pillarTag,
    showNewProjectLink,
    statusNote,
    timeText,
    type QuestView,
} from "./questView";
import { toReviewError } from "./reviewProblems";

function quest(overrides: Partial<QuestView> = {}): QuestView {
    return {
        id: "q1",
        status: "Draft",
        title: "Juice Lab",
        drivingQuestion: "How?",
        interests: ["Music", "Food"],
        hasNoticedText: false,
        sessions: 6,
        minutesPerSession: 45,
        missions: [],
        show: { title: "Market", audience: "Family", format: "Stall" },
        materials: ["fruit", "cups", "tape"],
        estimatedTotalCostZar: 45,
        adultSteps: ["Cutting fruit."],
        safetyNotes: ["Check for allergies."],
        ...overrides,
    };
}

describe("pillarTag", () => {
    it("maps each pillar to its label and token class with dark text", () => {
        expect(pillarTag("Create")).toEqual({
            label: "Create",
            className: "bg-create text-on-accent",
        });
        expect(pillarTag("Discover").className).toBe(
            "bg-discover text-on-accent",
        );
        expect(pillarTag("Engineer").className).toBe(
            "bg-engineer text-on-accent",
        );
        expect(pillarTag("Build").className).toBe("bg-build text-on-accent");
    });

    it("styles Show with the accent", () => {
        expect(pillarTag("Show")).toEqual({
            label: "Show",
            className: "bg-accent text-on-accent",
        });
    });
});

describe("headerText", () => {
    it("lists the interests", () => {
        expect(headerText(quest())).toBe("Your project idea · Music + Food");
    });

    it("adds the noticed idea", () => {
        expect(headerText(quest({ hasNoticedText: true }))).toBe(
            "Your project idea · Music + Food + something you noticed",
        );
        expect(headerText(quest({ interests: [], hasNoticedText: true }))).toBe(
            "Your project idea · something you noticed",
        );
    });
});

describe("side panel text", () => {
    it("joins materials into one sentence", () => {
        expect(materialsText(["fruit", "cups", "tape"])).toBe(
            "fruit, cups and tape",
        );
        expect(materialsText(["paper"])).toBe("paper");
        expect(materialsText([])).toBe("");
    });

    it("rounds the cost to whole rand and accepts strings", () => {
        expect(costText(44.6)).toBe("About R45");
        expect(costText("45")).toBe("About R45");
        expect(needText(quest())).toBe("Fruit, cups and tape. About R45.");
    });

    it("says sessions and minutes", () => {
        expect(timeText(quest())).toBe("6 sessions, about 45 minutes each");
        expect(timeText(quest({ sessions: "1" }))).toBe(
            "1 session, about 45 minutes each",
        );
    });

    it("lists adult steps then safety notes", () => {
        expect(adultHelpItems(quest())).toEqual([
            "Cutting fruit.",
            "Check for allergies.",
        ]);
    });
});

describe("actionState and statusNote", () => {
    it("shows the buttons only for a draft", () => {
        expect(actionState("Draft", false)).toEqual({
            showButtons: true,
            disabled: false,
        });
        expect(actionState("AwaitingApproval", false).showButtons).toBe(false);
        expect(actionState("Replaced", false).showButtons).toBe(false);
    });

    it("disables the buttons while something is pending", () => {
        expect(actionState("Draft", true).disabled).toBe(true);
    });

    it("has a note for sent and replaced, none for a draft", () => {
        expect(statusNote("AwaitingApproval")).toBe(
            "Sent! Your parent will check it.",
        );
        expect(statusNote("Replaced")).toBe(
            "You asked for a new idea instead.",
        );
        expect(statusNote("Draft")).toBeUndefined();
    });
});

describe("toReviewError", () => {
    it("treats a not-draft conflict as the project having changed", () => {
        expect(toReviewError(409, { code: "quest_not_draft" })).toEqual({
            kind: "changed",
        });
    });

    it("shows the kind title for a limit", () => {
        expect(toReviewError(429, { title: "Come back tomorrow!" })).toEqual({
            kind: "limit",
            message: "Come back tomorrow!",
        });
    });

    it("falls back when the limit has no title", () => {
        expect(toReviewError(429, {}).kind).toBe("limit");
    });

    it("handles signed out and anything else", () => {
        expect(toReviewError(401, null)).toEqual({ kind: "signed_out" });
        expect(toReviewError(500, null).kind).toBe("unknown");
    });
});

describe("approved and rejected projects", () => {
    it("statusNote_approved_saysYourParentSaidYes", () => {
        expect(statusNote("Approved")).toBe(
            "Your parent said yes! You can start soon.",
        );
    });

    it("statusNote_rejected_asksForNewIdea", () => {
        expect(statusNote("Rejected")).toBe(
            "Your parent asked for a new idea.",
        );
    });

    it("actionState_approvedOrRejected_hidesButtons", () => {
        expect(actionState("Approved", false).showButtons).toBe(false);
        expect(actionState("Rejected", false).showButtons).toBe(false);
    });

    it("showNewProjectLink_onlyWhenRejected", () => {
        expect(showNewProjectLink("Rejected")).toBe(true);
        expect(showNewProjectLink("Approved")).toBe(false);
    });
});
