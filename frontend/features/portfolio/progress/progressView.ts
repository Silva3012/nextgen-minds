import type { components } from "@/lib/api/schema";

export type ProgressView = components["schemas"]["ProgressView"];
export type PillarProgress = components["schemas"]["PillarProgress"];
export type BadgeView = components["schemas"]["BadgeView"];
type Pillar = components["schemas"]["Pillar"];

/** Pillar colour classes from the design tokens. Show (and badges with no pillar) use the accent. */
const dotClasses: Record<Pillar, string> = {
    Create: "bg-create",
    Discover: "bg-discover",
    Engineer: "bg-engineer",
    Build: "bg-build",
    Show: "bg-accent",
};

export function pillarDotClass(pillar: Pillar | null): string {
    return pillar ? dotClasses[pillar] : dotClasses.Show;
}

/** "Create Spark · Discover Practise · Engineer Spark · Build Spark" for the parent's list. */
export function levelsLine(pillars: readonly PillarProgress[]): string {
    return pillars.map((p) => `${p.pillar} ${p.level}`).join(" · ");
}

/** The line under a badge title: the project for a Quest stamp, else nothing. */
export function badgeDetail(badge: BadgeView): string | null {
    return badge.questTitle?.trim() ? badge.questTitle : null;
}
