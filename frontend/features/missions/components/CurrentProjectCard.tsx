import Link from "next/link";
import { pillarTag } from "@/features/quests/questView";
import {
    currentLine,
    currentMission,
    inOrder,
    interestsLine,
    type AssignmentView,
} from "../missionView";
import { PillarStrip } from "./PillarStrip";
import { ProgressBar } from "./ProgressBar";

/** Screen 3: the project the child is on, with a way back into the next mission. */
export function CurrentProjectCard({
    view,
}: Readonly<{ view: AssignmentView }>) {
    const next = currentMission(view);
    const tag = next ? pillarTag(next.pillar) : undefined;
    return (
        <section
            aria-labelledby="current-project"
            className="flex flex-col gap-4 rounded-card bg-surface p-7"
        >
            <div className="flex flex-wrap justify-between gap-2">
                <p className="text-xs font-semibold tracking-[0.06em] text-muted uppercase">
                    Current project
                    {view.interests.length > 0
                        ? ` · ${interestsLine(view)}`
                        : ""}
                </p>
                {tag && next ? (
                    <span
                        className={`rounded-full px-2.5 py-1 text-xs font-bold ${tag.className}`}
                    >
                        Next: {next.pillar}
                    </span>
                ) : null}
            </div>
            <h2
                id="current-project"
                className="font-heading text-[28px] leading-tight"
            >
                {view.title}
            </h2>
            <p className="text-base text-foreground/90">{currentLine(view)}</p>
            <div className="flex">
                <ProgressBar view={view} />
            </div>
            <PillarStrip missions={inOrder(view)} />
            <Link
                href={`/missions/${view.assignmentId}`}
                className="inline-flex h-[52px] items-center justify-center self-start rounded-full bg-accent px-7 text-base font-bold text-on-accent hover:bg-accent-hover hover:text-on-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
            >
                Continue mission
            </Link>
        </section>
    );
}
