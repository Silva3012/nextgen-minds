import { render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import type { PendingApproval } from "../approvalView";
import { ApprovalCard } from "./ApprovalCard";

const approval: PendingApproval = {
    questId: "q1",
    childId: "c1",
    childName: "Amara",
    title: "Build a bird feeder",
    sessions: 3,
    minutesPerSession: 45,
    missionCount: 5,
    estimatedTotalCostZar: 40,
    adultSteps: [],
    safetyNotes: [],
    missions: [],
    sentAt: "2026-12-20T10:00:00Z",
};

describe("ApprovalCard", () => {
    it("shows the usual labels when nothing is being sent", () => {
        render(
            <ApprovalCard
                approval={approval}
                disabled={false}
                onAnswer={vi.fn()}
            />,
        );

        expect(screen.getByRole("button", { name: "Approve" })).toBeEnabled();
        expect(
            screen.getByRole("button", { name: "Ask for a new idea" }),
        ).toBeEnabled();
    });

    it("says Approving on the approve button only while that answer is sent", () => {
        render(
            <ApprovalCard
                approval={approval}
                disabled
                answering="approve"
                onAnswer={vi.fn()}
            />,
        );

        expect(
            screen.getByRole("button", { name: "Approving…" }),
        ).toBeDisabled();
        expect(
            screen.getByRole("button", { name: "Ask for a new idea" }),
        ).toBeDisabled();
    });

    it("says Asking on the new-idea button while that answer is sent", () => {
        render(
            <ApprovalCard
                approval={approval}
                disabled
                answering="reject"
                onAnswer={vi.fn()}
            />,
        );

        expect(screen.getByRole("button", { name: "Asking…" })).toBeDisabled();
        expect(screen.getByRole("button", { name: "Approve" })).toBeDisabled();
    });
});
