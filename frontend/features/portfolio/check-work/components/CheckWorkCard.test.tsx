import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { CheckWorkItem } from "../checkWorkView";
import { CheckWorkCard } from "./CheckWorkCard";

const item: CheckWorkItem = {
    childId: "c1",
    childName: "Amara",
    avatar: "sun",
    assignmentId: "a1",
    missionKey: "m1",
    questTitle: "Bird feeder",
    missionTitle: "Sketch your feeder",
    pillar: "Create",
    completedAt: "2026-12-20T10:00:00Z",
    reflection: null,
    evidence: [],
};

describe("CheckWorkCard", () => {
    it("says Confirm when nothing is being sent", () => {
        render(
            <CheckWorkCard
                item={item}
                id="x"
                disabled={false}
                onConfirm={vi.fn()}
            />,
        );

        expect(screen.getByRole("button", { name: "Confirm" })).toBeEnabled();
    });

    it("says Confirming while this card's confirm is on its way", () => {
        render(
            <CheckWorkCard
                item={item}
                id="x"
                disabled
                confirming
                onConfirm={vi.fn()}
            />,
        );

        expect(
            screen.getByRole("button", { name: "Confirming…" }),
        ).toBeDisabled();
    });
});
