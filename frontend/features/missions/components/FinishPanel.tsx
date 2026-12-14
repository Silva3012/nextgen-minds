import { minutesText, type AssignmentMission } from "../missionView";

type FinishPanelProps = {
    mission: AssignmentMission;
    pending: boolean;
    problem: string | undefined;
    onFinish: () => void;
};

/** Side panel: what to show, how long it takes, and the Finish button. (Uploads arrive in S3.2.) */
export function FinishPanel({
    mission,
    pending,
    problem,
    onFinish,
}: Readonly<FinishPanelProps>) {
    return (
        <aside className="flex min-w-0 flex-[2_1_320px] flex-col gap-4 rounded-card bg-surface p-6">
            <h2 className="font-heading text-xl">Show what you made</h2>
            <p className="text-base leading-normal">{mission.evidencePrompt}</p>
            <p className="text-sm text-muted">{minutesText(mission)}</p>
            <button
                type="button"
                disabled={pending}
                onClick={onFinish}
                className="flex h-[52px] items-center justify-center rounded-full bg-accent px-6 text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
            >
                Finish mission
            </button>
            <p role="status" className="min-h-5 text-sm text-warning">
                {problem ?? ""}
            </p>
        </aside>
    );
}
