import { doneCount, type AssignmentView } from "../missionView";

/** One segment per mission; finished ones are filled. No inline styles, so no width maths. */
export function ProgressBar({ view }: Readonly<{ view: AssignmentView }>) {
    const done = doneCount(view);
    return (
        <div
            role="img"
            aria-label={`${done} of ${view.missions.length} missions done`}
            className="flex h-2.5 min-w-24 flex-1 gap-1"
        >
            {view.missions.map((mission) => (
                <span
                    key={mission.key}
                    className={`h-full flex-1 rounded-full ${mission.state === "Done" ? "bg-accent" : "bg-border"}`}
                />
            ))}
        </div>
    );
}
