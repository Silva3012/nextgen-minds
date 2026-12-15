import type { components } from "@/lib/api/schema";

export type PortfolioView = components["schemas"]["PortfolioView"];
export type PortfolioProject = components["schemas"]["PortfolioProjectView"];
type Pillar = components["schemas"]["Pillar"];

/** Create, Discover, Engineer, Build, then the final Show mission. */
export const pillarOrder: readonly Pillar[] = [
    "Create",
    "Discover",
    "Engineer",
    "Build",
    "Show",
];

export type PillarMark = {
    pillar: Pillar;
    done: boolean;
    /** Written for everyone, e.g. "Create: done". Screen readers get this; the mark is never colour only. */
    label: string;
};

/** "In progress · 4 of 6 missions" or "Finished". */
export function statusLine(
    project: Pick<
        PortfolioProject,
        "status" | "missionsDone" | "missionsTotal"
    >,
): string {
    if (project.status === "Finished") return "Finished";
    return `In progress · ${Number(project.missionsDone)} of ${Number(project.missionsTotal)} missions`;
}

/** One mark per pillar, always in the same order, saying whether it has evidence. */
export function pillarMarks(
    pillarsWithEvidence: readonly Pillar[],
): PillarMark[] {
    return pillarOrder.map((pillar) => {
        const done = pillarsWithEvidence.includes(pillar);
        return {
            pillar,
            done,
            label: `${pillar}: ${done ? "done" : "not yet"}`,
        };
    });
}

export function coverAlt(title: string): string {
    return `Photo of your work on ${title}`;
}

/** Only unfinished projects open the mission player. */
export function projectHref(project: PortfolioProject): string | null {
    return project.status === "InProgress"
        ? `/missions/${project.assignmentId}`
        : null;
}
