import { nowBorder, stripLabel, type AssignmentView } from "../missionView";

/** One chip per mission: "Create done", "Engineer now", "Build next". Plain text, no colour-only meaning. */
export function PillarStrip({
    missions,
}: Readonly<{ missions: AssignmentView["missions"] }>) {
    return (
        <ul aria-label="Your missions" className="flex flex-wrap gap-2">
            {missions.map((mission) => (
                <li
                    key={mission.key}
                    className={
                        mission.state === "Now"
                            ? `rounded-full border px-2.5 py-1.5 text-[13px] text-foreground ${nowBorder(mission.pillar)}`
                            : "rounded-full border border-border bg-border px-2.5 py-1.5 text-[13px] text-muted"
                    }
                >
                    {stripLabel(mission)}
                </li>
            ))}
        </ul>
    );
}
