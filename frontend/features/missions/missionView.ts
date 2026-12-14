import type { components } from "@/lib/api/schema";
import type { MissionPillar } from "@/features/quests/questView";

export type AssignmentView = components["schemas"]["AssignmentView"];
export type AssignmentMission = AssignmentView["missions"][number];
export type MissionState = AssignmentMission["state"];

/** Border colour that marks the mission the child is on, per pillar (design tokens). */
const nowBorders: Record<MissionPillar, string> = {
    Create: "border-create",
    Discover: "border-discover",
    Engineer: "border-engineer",
    Build: "border-build",
    Show: "border-accent",
};

export function nowBorder(pillar: MissionPillar): string {
    return nowBorders[pillar];
}

/** The API sends whole numbers as `number | string`. */
export function toNumber(value: number | string): number {
    return Number(value);
}

/** Missions in the Quest's order, whatever order they arrive in. */
export function inOrder(view: AssignmentView): AssignmentMission[] {
    return [...view.missions].sort(
        (a, b) => toNumber(a.order) - toNumber(b.order),
    );
}

/** The mission the child works on now, or undefined once all are done. */
export function currentMission(
    view: AssignmentView,
): AssignmentMission | undefined {
    return inOrder(view).find((m) => m.state === "Now");
}

export function doneCount(view: AssignmentView): number {
    return view.missions.filter((m) => m.state === "Done").length;
}

/** "Mission 4 of 6": the mission being worked on (the last one once all are done). */
export function missionNumber(view: AssignmentView): number {
    const total = view.missions.length;
    return Math.min(doneCount(view) + 1, total);
}

export function missionOfText(view: AssignmentView): string {
    return `Mission ${missionNumber(view)} of ${view.missions.length}`;
}

/** Player header: "Juice Lab · Mission 4 of 6". */
export function headerText(view: AssignmentView): string {
    return `${view.title} · ${missionOfText(view)}`;
}

/** Home card line: "Mission 4 of 6 · Build a cooler box". */
export function currentLine(view: AssignmentView): string {
    const mission = currentMission(view);
    const text = missionOfText(view);
    return mission ? `${text} · ${mission.title}` : text;
}

/** "Music + Food" */
export function interestsLine(view: AssignmentView): string {
    return view.interests.join(" + ");
}

/** "Engineer done", "Engineer now", "Build next". */
export function stripLabel(mission: AssignmentMission): string {
    return `${mission.pillar} ${mission.state.toLowerCase()}`;
}

/** What the speaker reads: the title, each numbered step, then the coach question. */
export function speechText(mission: AssignmentMission): string {
    const steps = mission.steps.map((s, i) => `Step ${i + 1}. ${s}`);
    const think = `Think about this: ${mission.coachQuestion}`;
    return [mission.title, ...steps, think].join(". ").replace(/\.\./g, ".");
}

/** A kind line for the minutes, e.g. "About 20 minutes". */
export function minutesText(mission: AssignmentMission): string {
    const minutes = toNumber(mission.minutes);
    return `About ${minutes} ${minutes === 1 ? "minute" : "minutes"}`;
}
