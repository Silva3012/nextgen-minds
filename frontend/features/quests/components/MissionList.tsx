import { pillarTag, type QuestView } from "../questView";

/** The missions in order, each with its pillar tag. Text only: nothing from the AI is treated as markup. */
export function MissionList({
    missions,
}: Readonly<{ missions: QuestView["missions"] }>) {
    return (
        <ol aria-label="Missions" className="flex flex-col gap-2.5">
            {missions.map((mission) => {
                const tag = pillarTag(mission.pillar);
                return (
                    <li
                        key={mission.key}
                        className="flex flex-col gap-2 rounded-card-sm bg-surface px-[18px] py-3.5"
                    >
                        <div className="flex items-center gap-4">
                            <span
                                className={`w-[76px] shrink-0 rounded-full px-2 py-1 text-center text-xs font-bold ${tag.className}`}
                            >
                                {tag.label}
                            </span>
                            <span className="min-w-0 text-base">
                                {mission.title}
                            </span>
                        </div>
                        <p className="text-sm text-muted">
                            <span className="font-semibold">
                                Coach question:
                            </span>{" "}
                            {mission.coachQuestion}
                        </p>
                    </li>
                );
            })}
        </ol>
    );
}
