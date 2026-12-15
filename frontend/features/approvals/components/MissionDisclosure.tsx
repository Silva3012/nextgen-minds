"use client";

import { useId, useState } from "react";
import { pillarTag } from "@/features/quests/questView";
import {
    minutesText,
    missionsToggleText,
    type PendingApproval,
} from "../approvalView";

/** "View all N missions": a button that opens the list inline. */
export function MissionDisclosure({
    missions,
}: Readonly<{ missions: PendingApproval["missions"] }>) {
    const [open, setOpen] = useState(false);
    const listId = useId();
    return (
        <div className="flex flex-col gap-3">
            <button
                type="button"
                aria-expanded={open}
                aria-controls={listId}
                onClick={() => setOpen((value) => !value)}
                className="min-h-11 self-start text-[15px] font-semibold text-accent hover:text-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
            >
                {missionsToggleText(missions.length, open)}
            </button>
            <ol id={listId} hidden={!open} className="flex flex-col gap-2.5">
                {missions.map((mission) => {
                    const tag = pillarTag(mission.pillar);
                    return (
                        <li
                            key={String(mission.order)}
                            className="flex flex-col gap-2 rounded-card-sm bg-background px-4 py-3"
                        >
                            <div className="flex items-center gap-3">
                                <span
                                    className={`w-[76px] shrink-0 rounded-full px-2 py-1 text-center text-xs font-bold ${tag.className}`}
                                >
                                    {tag.label}
                                </span>
                                <span className="min-w-0 flex-1 text-base">
                                    {mission.title}
                                </span>
                                <span className="shrink-0 text-sm text-muted">
                                    {minutesText(mission.minutes)}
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
        </div>
    );
}
