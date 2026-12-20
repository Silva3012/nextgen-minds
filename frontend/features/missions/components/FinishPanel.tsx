import { EvidencePanel } from "@/features/portfolio/components/EvidencePanel";
import { finishHint, hasEvidence } from "@/features/portfolio/evidenceView";
import { useMissionEvidence } from "@/features/portfolio/hooks/useMissionEvidence";
import { minutesText, type AssignmentMission } from "../missionView";

type FinishPanelProps = {
    assignmentId: string;
    mission: AssignmentMission;
    pending: boolean;
    problem: string | undefined;
    onFinish: () => void;
};

/** Side panel: what to show, the evidence tools, and a Finish button that waits for evidence. */
export function FinishPanel({
    assignmentId,
    mission,
    pending,
    problem,
    onFinish,
}: Readonly<FinishPanelProps>) {
    const evidence = useMissionEvidence(assignmentId, mission.key);
    const ready = hasEvidence(evidence.data?.items);
    const note = problem ?? (ready ? "" : finishHint);

    return (
        <aside className="flex min-w-0 flex-[2_1_320px] flex-col gap-4 rounded-card bg-surface p-6">
            <h2 className="font-heading text-xl">Show what you made</h2>
            <p className="text-base leading-normal">{mission.evidencePrompt}</p>
            <p className="text-sm text-muted">{minutesText(mission)}</p>
            <EvidencePanel
                key={mission.key}
                assignmentId={assignmentId}
                missionKey={mission.key}
            />
            <button
                type="button"
                disabled={pending || !ready}
                aria-describedby="finish-note"
                onClick={onFinish}
                className="flex h-[52px] items-center justify-center rounded-full bg-accent px-6 text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
            >
                {pending ? "Finishing…" : "Finish mission"}
            </button>
            <p
                id="finish-note"
                role="status"
                className="min-h-5 text-sm text-warning"
            >
                {note}
            </p>
        </aside>
    );
}
