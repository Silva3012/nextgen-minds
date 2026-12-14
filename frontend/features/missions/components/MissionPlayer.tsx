"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect } from "react";
import { useAssignment } from "../hooks/useAssignment";
import { useFinishMission } from "../hooks/useFinishMission";
import { currentMission, headerText, inOrder } from "../missionView";
import { FinishPanel } from "./FinishPanel";
import { MissionBody } from "./MissionBody";
import { PillarStrip } from "./PillarStrip";
import { PlayerMessage } from "./PlayerMessage";
import { ProgressBar } from "./ProgressBar";

/** Screen 7: work through the missions one at a time. */
export function MissionPlayer({
    assignmentId,
}: Readonly<{ assignmentId: string }>) {
    const router = useRouter();
    const query = useAssignment(assignmentId);
    const finish = useFinishMission(assignmentId);
    const outcome = query.data;
    const signedOut = outcome?.kind === "signed_out";

    useEffect(() => {
        if (signedOut) router.replace("/login/child");
    }, [signedOut, router]);

    if (signedOut) return <PlayerMessage title="Let's log you in again" />;
    if (query.isPending) return <PlayerMessage title="Getting your mission…" />;
    if (query.isError && !outcome)
        return (
            <PlayerMessage title="We can't open it right now">
                <p className="text-muted">
                    Something went wrong. Please try again.
                </p>
                <button
                    type="button"
                    onClick={() => void query.refetch()}
                    className="inline-flex h-[52px] items-center rounded-full bg-accent px-7 text-base font-bold text-on-accent"
                >
                    Try again
                </button>
            </PlayerMessage>
        );
    if (!outcome || outcome.kind !== "found")
        return (
            <PlayerMessage title="We can't find that project" homeLink>
                <p className="text-muted">Maybe the link is old.</p>
            </PlayerMessage>
        );

    const view = outcome.assignment;
    const mission = currentMission(view);
    if (view.status === "Completed" || !mission)
        return (
            <PlayerMessage title={`You finished ${view.title}!`} homeLink>
                <p className="text-muted">Great work. Every mission is done.</p>
            </PlayerMessage>
        );

    const problem =
        finish.isError || finish.data?.kind === "not_found"
            ? "Something went wrong. Please try again."
            : undefined;

    return (
        <div className="flex flex-col gap-8">
            <div className="flex flex-wrap items-center gap-x-6 gap-y-3">
                <span className="text-sm text-muted">{headerText(view)}</span>
                <ProgressBar view={view} />
                <Link
                    href="/"
                    className="inline-flex min-h-11 items-center text-sm font-semibold"
                >
                    Save and exit
                </Link>
            </div>
            <div className="flex flex-wrap items-start gap-8">
                <MissionBody mission={mission} />
                <FinishPanel
                    mission={mission}
                    pending={finish.isPending}
                    problem={problem}
                    onFinish={() => finish.mutate(mission.key)}
                />
            </div>
            <PillarStrip missions={inOrder(view)} />
        </div>
    );
}
