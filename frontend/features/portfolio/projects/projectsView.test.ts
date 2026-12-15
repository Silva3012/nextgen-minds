import { describe, expect, it } from "vitest";
import {
    coverAlt,
    pillarMarks,
    projectHref,
    statusLine,
    type PortfolioProject,
} from "./projectsView";

const project = (over: Partial<PortfolioProject>): PortfolioProject => ({
    assignmentId: "a1",
    questTitle: "Juice Lab",
    status: "InProgress",
    missionsDone: 4,
    missionsTotal: 6,
    pillarsWithEvidence: [],
    hasStamp: false,
    cover: null,
    lastActivityAt: "2026-12-01T10:00:00Z",
    ...over,
});

describe("statusLine", () => {
    it("shows progress for a project in progress", () => {
        expect(statusLine(project({}))).toBe("In progress · 4 of 6 missions");
    });
    it("says Finished for a finished project", () => {
        expect(statusLine(project({ status: "Finished" }))).toBe("Finished");
    });
});

describe("pillarMarks", () => {
    it("returns all five pillars in order with done flags and text labels", () => {
        const marks = pillarMarks(["Discover", "Create"]);
        expect(marks.map((m) => m.pillar)).toEqual([
            "Create",
            "Discover",
            "Engineer",
            "Build",
            "Show",
        ]);
        expect(marks.map((m) => m.done)).toEqual([
            true,
            true,
            false,
            false,
            false,
        ]);
        expect(marks[0]?.label).toBe("Create: done");
        expect(marks[2]?.label).toBe("Engineer: not yet");
    });
});

describe("coverAlt and projectHref", () => {
    it("writes the alt text", () => {
        expect(coverAlt("Juice Lab")).toBe("Photo of your work on Juice Lab");
    });
    it("links only in-progress projects", () => {
        expect(projectHref(project({}))).toBe("/missions/a1");
        expect(projectHref(project({ status: "Finished" }))).toBeNull();
    });
});
