"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect } from "react";
import { finishHint } from "@/features/portfolio/evidenceView";
import { useAssignment } from "../hooks/useAssignment";
import { useFinishMission } from "../hooks/useFinishMission";
import { currentMission, headerText, inOrder } from "../missionView";
import { FinishPanel } from "./FinishPanel";
import { MissionPlayerSkeleton } from "./MissionPlayerSkeleton";
import { MissionBody } from "./MissionBody";
import { PillarStrip } from "./PillarStrip";
import { PlayerMessage, linkButton } from "./PlayerMessage";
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
    if (query.isPending) return <MissionPlayerSkeleton />;
    if (query.isError && !outcome)
        return (
            <PlayerMessage title="We can't open it right now">
                <p className="text-muted">
                    Something went wrong. Please try again.
                </p>
                <button
                    type="button"
                    onClick={() => void query.refetch()}
                    className={linkButton}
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

    const answeredThisMission = finish.variables === mission.key;
    const failed =
        answeredThisMission &&
        (finish.isError || finish.data?.kind === "not_found");
    const problem = failed
        ? "Something went wrong. Please try again."
        : answeredThisMission && finish.data?.kind === "evidence_required"
          ? finishHint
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
                    assignmentId={assignmentId}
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
