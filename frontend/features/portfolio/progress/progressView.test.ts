import { describe, expect, it } from "vitest";
import {
    badgeDetail,
    levelsLine,
    pillarDotClass,
    type BadgeView,
    type PillarProgress,
} from "./progressView";

const p = (
    pillar: PillarProgress["pillar"],
    level: PillarProgress["level"],
    confirmedCount = 0,
    nextLevelAt: PillarProgress["nextLevelAt"] = 2,
): PillarProgress => ({ pillar, level, confirmedCount, nextLevelAt });

describe("levelsLine", () => {
    it("joins the four pillars in the order given", () => {
        expect(
            levelsLine([
                p("Create", "Spark"),
                p("Discover", "Practise"),
                p("Engineer", "Spark"),
                p("Build", "Strong"),
            ]),
        ).toBe(
            "Create Spark · Discover Practise · Engineer Spark · Build Strong",
        );
    });
});

describe("pillarDotClass", () => {
    it("uses the pillar token and falls back to the accent", () => {
        expect(pillarDotClass("Discover")).toBe("bg-discover");
        expect(pillarDotClass(null)).toBe("bg-accent");
    });
});

describe("badgeDetail", () => {
    const badge: BadgeView = {
        key: "quest-stamp-1",
        title: "Quest stamp",
        pillar: null,
        questTitle: "Juice Lab",
        earnedAt: "2026-12-15T10:00:00Z",
    };
    it("shows the project title for a Quest stamp", () => {
        expect(badgeDetail(badge)).toBe("Juice Lab");
    });
    it("is null without one", () => {
        expect(badgeDetail({ ...badge, questTitle: null })).toBeNull();
    });
});
