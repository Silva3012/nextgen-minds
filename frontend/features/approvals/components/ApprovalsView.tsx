"use client";

import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { CardListSkeleton } from "@/components/CardListSkeleton";
import {
    noteForOutcome,
    waitingText,
    type Answer,
    type PendingApproval,
} from "../approvalView";
import { useAnswerApproval, useApprovals } from "../hooks/useApprovals";
import { ApprovalCard } from "./ApprovalCard";

/** Screen 6: every project waiting for a yes. */
export function ApprovalsView() {
    const router = useRouter();
    const query = useApprovals();
    const answer = useAnswerApproval();
    const [note, setNote] = useState("");
    const outcome = query.data;

    // A lock or sign-out found mid-visit: reload the layout, which shows the gate or sign-in.
    const kicked = outcome?.kind === "locked" || outcome?.kind === "signed_out";
    useEffect(() => {
        if (kicked) router.refresh();
    }, [kicked, router]);

    function onAnswer(questId: string, childName: string, which: Answer) {
        answer.mutate(
            { questId, answer: which },
            {
                onSuccess: (result) => {
                    setNote(noteForOutcome(result, which, childName) ?? "");
                    // Reload the layout: the nav badge changes, or the gate / sign-in shows.
                    if (result.kind !== "unknown") router.refresh();
                },
                onError: () =>
                    setNote("Something went wrong. Please try again."),
            },
        );
    }

    const approvals = outcome?.kind === "list" ? outcome.approvals : [];

    return (
        <div className="flex flex-col gap-6">
            <h1 className="font-heading text-4xl leading-tight">
                Approvals{" "}
                {approvals.length > 0 ? (
                    <span className="ml-1 rounded-full bg-accent px-3 py-1 align-middle font-sans text-sm font-bold text-on-accent">
                        {waitingText(approvals.length)}
                    </span>
                ) : null}
            </h1>
            <p role="status" className="min-h-6 text-base font-semibold">
                {note}
            </p>
            <Body
                pending={query.isPending}
                failed={query.isError}
                approvals={approvals}
                busy={answer.isPending}
                answering={answer.isPending ? answer.variables : undefined}
                onRetry={() => void query.refetch()}
                onAnswer={onAnswer}
            />
        </div>
    );
}

type BodyProps = {
    pending: boolean;
    failed: boolean;
    approvals: PendingApproval[];
    busy: boolean;
    answering: { questId: string; answer: Answer } | undefined;
    onRetry: () => void;
    onAnswer: (questId: string, childName: string, which: Answer) => void;
};

function Body({
    pending,
    failed,
    approvals,
    busy,
    answering,
    onRetry,
    onAnswer,
}: BodyProps) {
    if (pending) return <CardListSkeleton label="Getting your projects" />;
    if (failed)
        return (
            <section className="flex max-w-[560px] flex-col items-start gap-3 rounded-card bg-surface p-7">
                <p>We can&apos;t load your projects right now.</p>
                <button
                    type="button"
                    onClick={onRetry}
                    className="inline-flex h-11 items-center rounded-full border-2 border-input-border px-6 font-bold hover:border-accent"
                >
                    Try again
                </button>
            </section>
        );
    if (approvals.length === 0)
        return (
            <p className="max-w-[560px] rounded-card bg-surface p-7 text-lg">
                Nothing waiting. When your child sends a project, it shows up
                here.
            </p>
        );
    return (
        <div className="flex max-w-[860px] flex-col gap-6">
            {approvals.map((approval) => (
                <ApprovalCard
                    key={approval.questId}
                    approval={approval}
                    disabled={busy}
                    answering={
                        answering?.questId === approval.questId
                            ? answering.answer
                            : undefined
                    }
                    onAnswer={(which) =>
                        onAnswer(approval.questId, approval.childName, which)
                    }
                />
            ))}
        </div>
    );
}
