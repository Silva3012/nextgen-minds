import { describe, expect, it } from "vitest";
import {
    answeredText,
    helpText,
    materialsCostText,
    missionsToggleText,
    noteForOutcome,
    reviewLinkText,
    sessionsText,
    toAnswerOutcome,
    waitingText,
    type PendingApproval,
} from "./approvalView";

const approval = {
    sessions: 6,
    minutesPerSession: "45",
} as PendingApproval;

describe("card text", () => {
    it("sessionsText_sixByFortyFive_readsLikeTheDesign", () => {
        expect(sessionsText(approval)).toBe(
            "6 sessions · about 45 minutes each",
        );
    });

    it("sessionsText_oneSession_isSingular", () => {
        expect(sessionsText({ ...approval, sessions: 1 })).toBe(
            "1 session · about 45 minutes each",
        );
    });

    it("materialsCostText_roundsToWholeRand", () => {
        expect(materialsCostText(44.6)).toBe("Materials about R45");
        expect(materialsCostText("45")).toBe("Materials about R45");
    });

    it("missionsToggleText_countsAndFlips", () => {
        expect(missionsToggleText(6, false)).toBe("View all 6 missions");
        expect(missionsToggleText("1", false)).toBe("View all 1 mission");
        expect(missionsToggleText(6, true)).toBe("Hide the missions");
    });

    it("helpText_joinsStepsWithoutTrailingFullStops", () => {
        expect(helpText(["Cutting fruit.", "Using the blender"])).toBe(
            "You help with: Cutting fruit, Using the blender",
        );
        expect(helpText([])).toBeNull();
    });
});

describe("waiting text", () => {
    it("reviewLinkText_nothingWaiting_isNull", () => {
        expect(reviewLinkText(0)).toBeNull();
        expect(reviewLinkText(2)).toBe("2 waiting — review");
        expect(waitingText(1)).toBe("1 waiting");
    });
});

describe("answers", () => {
    it("answeredText_approveAndReject_useTheChildsName", () => {
        expect(answeredText("approve", "Lwazi")).toBe(
            "Approved. Lwazi can start soon.",
        );
        expect(answeredText("reject", "Lwazi")).toBe(
            "Lwazi will be asked for a new idea.",
        );
    });

    it("toAnswerOutcome_mapsStatuses", () => {
        expect(toAnswerOutcome(204, false).kind).toBe("done");
        expect(toAnswerOutcome(409, false).kind).toBe("already_answered");
        expect(toAnswerOutcome(404, false).kind).toBe("not_found");
        expect(toAnswerOutcome(401, false).kind).toBe("signed_out");
        expect(toAnswerOutcome(403, true).kind).toBe("locked");
        expect(toAnswerOutcome(403, false).kind).toBe("unknown");
        expect(toAnswerOutcome(500, false).kind).toBe("unknown");
    });

    it("noteForOutcome_alreadyAnswered_isKind", () => {
        expect(
            noteForOutcome({ kind: "already_answered" }, "approve", "Lwazi"),
        ).toBe("This project was already answered.");
        expect(noteForOutcome({ kind: "locked" }, "approve", "Lwazi")).toBe(
            undefined,
        );
    });
});
