import { describe, expect, it } from "vitest";
import {
    currentLine,
    currentMission,
    headerText,
    inOrder,
    minutesText,
    missionNumber,
    speechText,
    stripLabel,
    type AssignmentMission,
    type AssignmentView,
    type MissionState,
} from "./missionView";

function mission(
    order: number,
    state: MissionState,
    pillar: AssignmentMission["pillar"] = "Create",
): AssignmentMission {
    return {
        key: `m${order}`,
        order,
        pillar,
        title: `Mission ${order} title`,
        steps: ["Do this.", "Then that"],
        evidencePrompt: "Tell us.",
        minutes: 20,
        coachQuestion: "Why does it work?",
        state,
    };
}

function view(states: MissionState[]): AssignmentView {
    return {
        assignmentId: "a1",
        questId: "q1",
        title: "Juice Lab",
        interests: ["Music", "Food"],
        status: "Active",
        missions: states.map((s, i) => mission(i + 1, s)),
    };
}

describe("missionView", () => {
    it("numbers the mission being worked on", () => {
        const v = view(["Done", "Done", "Done", "Now", "Next", "Next"]);
        expect(missionNumber(v)).toBe(4);
        expect(headerText(v)).toBe("Juice Lab · Mission 4 of 6");
        expect(currentLine(v)).toBe("Mission 4 of 6 · Mission 4 title");
    });

    it("stays on the last number once everything is done", () => {
        const v = view(["Done", "Done"]);
        expect(missionNumber(v)).toBe(2);
        expect(currentMission(v)).toBeUndefined();
        expect(currentLine(v)).toBe("Mission 2 of 2");
    });

    it("finds the current mission", () => {
        expect(currentMission(view(["Done", "Now", "Next"]))?.key).toBe("m2");
    });

    it("sorts missions by order", () => {
        const v = view(["Done", "Now"]);
        v.missions.reverse();
        expect(inOrder(v).map((m) => m.key)).toEqual(["m1", "m2"]);
    });

    it("labels the strip with pillar and state", () => {
        expect(stripLabel(mission(1, "Done", "Discover"))).toBe(
            "Discover done",
        );
        expect(stripLabel(mission(2, "Now", "Engineer"))).toBe("Engineer now");
        expect(stripLabel(mission(3, "Next", "Show"))).toBe("Show next");
    });

    it("builds the read-aloud text from the title, numbered steps and the coach question", () => {
        expect(speechText(mission(1, "Now"))).toBe(
            "Mission 1 title. Step 1. Do this. Step 2. Then that. Think about this: Why does it work?",
        );
    });

    it("words the minutes", () => {
        expect(minutesText(mission(1, "Now"))).toBe("About 20 minutes");
        expect(minutesText({ ...mission(1, "Now"), minutes: "1" })).toBe(
            "About 1 minute",
        );
    });
});
