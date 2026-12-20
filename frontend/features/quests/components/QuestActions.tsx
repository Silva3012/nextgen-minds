"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect } from "react";
import { StartMissionsButton } from "@/features/missions/components/StartMissionsButton";
import { useReviewQuest } from "../hooks/useReviewQuest";
import {
    actionState,
    showNewProjectLink,
    statusNote,
    type QuestView,
} from "../questView";
import type { ReviewError } from "../reviewProblems";

const primary =
    "flex h-[52px] w-full items-center justify-center rounded-full bg-accent px-6 text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60";
const secondary =
    "flex h-12 w-full items-center justify-center rounded-full border-2 border-input-border bg-transparent px-6 text-[15px] font-bold text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60";

/** Send to a parent, or ask for a new idea. Only a draft shows the buttons. */
export function QuestActions({
    questId,
    status,
}: Readonly<{ questId: string; status: QuestView["status"] }>) {
    const router = useRouter();
    const { send, regenerate } = useReviewQuest(questId);
    const state = actionState(
        status,
        // Stay disabled after a new idea is accepted, until the page navigates away.
        send.isPending || regenerate.isPending || regenerate.isSuccess,
    );

    const failure: ReviewError | undefined =
        (send.data && !send.data.ok ? send.data.error : undefined) ??
        (regenerate.data && !regenerate.data.ok
            ? regenerate.data.error
            : undefined);
    const problem =
        failure?.kind === "limit" || failure?.kind === "unknown"
            ? failure.message
            : send.isError || regenerate.isError
              ? "Something went wrong. Please try again."
              : undefined;

    const signedOut = failure?.kind === "signed_out";
    useEffect(() => {
        if (signedOut) router.replace("/login/child");
    }, [signedOut, router]);

    const note = statusNote(status);
    if (!state.showButtons)
        return (
            <div role="status" className="flex flex-col gap-3">
                {note ? <p className="text-base font-bold">{note}</p> : null}
                {status === "Approved" ? (
                    <StartMissionsButton questId={questId} />
                ) : null}
                {showNewProjectLink(status) ? (
                    <Link
                        href="/projects/new"
                        className="inline-flex h-[52px] items-center justify-center rounded-full bg-accent px-6 text-base font-bold text-on-accent hover:bg-accent-hover hover:text-on-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                    >
                        New project
                    </Link>
                ) : null}
                <Link
                    href="/"
                    className="inline-flex min-h-11 items-center font-bold"
                >
                    Back home
                </Link>
            </div>
        );

    return (
        <div className="flex flex-col gap-3">
            <button
                type="button"
                disabled={state.disabled}
                onClick={() => send.mutate()}
                className={primary}
            >
                {send.isPending ? "Sending…" : "Send to my parent"}
            </button>
            <button
                type="button"
                disabled={state.disabled}
                onClick={() =>
                    regenerate.mutate(undefined, {
                        onSuccess: (outcome) => {
                            if (outcome.ok)
                                router.replace(
                                    `/projects/new/${outcome.requestId}`,
                                );
                        },
                    })
                }
                className={secondary}
            >
                {/* Only an accepted new idea keeps the label: a refused one (e.g. the daily limit) says why below. */}
                {regenerate.isPending || regenerate.data?.ok === true
                    ? "Getting a new idea…"
                    : "Give me a new idea"}
            </button>
            <p role="status" className="min-h-5 text-sm text-warning">
                {problem ?? ""}
            </p>
        </div>
    );
}
