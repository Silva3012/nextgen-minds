import type { components } from "@/lib/api/schema";

export type QuestView = components["schemas"]["QuestView"];
export type QuestStatus = QuestView["status"];
export type MissionPillar = QuestView["missions"][number]["pillar"];

type PillarTag = { label: string; className: string };

/** Pillar tag colours from the design tokens. Show uses the accent, like the design. */
const pillarTags: Record<MissionPillar, PillarTag> = {
    Create: { label: "Create", className: "bg-create text-on-accent" },
    Discover: { label: "Discover", className: "bg-discover text-on-accent" },
    Engineer: { label: "Engineer", className: "bg-engineer text-on-accent" },
    Build: { label: "Build", className: "bg-build text-on-accent" },
    Show: { label: "Show", className: "bg-accent text-on-accent" },
};

export function pillarTag(pillar: MissionPillar): PillarTag {
    return pillarTags[pillar];
}

/** The API sends whole numbers as `number | string`. */
function toNumber(value: number | string): number {
    return Number(value);
}

/** "Music + Food", plus "something you noticed" when the child typed their own idea (design screen 5). */
export function interestsText(view: QuestView): string {
    const parts = [...view.interests];
    if (view.hasNoticedText) parts.push("something you noticed");
    return parts.join(" + ");
}

export function headerText(view: QuestView): string {
    const interests = interestsText(view);
    return interests ? `Your project idea · ${interests}` : "Your project idea";
}

/** "Fruit, cups and tape" */
export function materialsText(materials: readonly string[]): string {
    const items = materials.map((m) => m.trim()).filter((m) => m.length > 0);
    if (items.length <= 1) return items.join("");
    return `${items.slice(0, -1).join(", ")} and ${items[items.length - 1]}`;
}

/** "About R45", rounded to whole rand. */
export function costText(rand: number | string): string {
    return `About R${Math.round(toNumber(rand))}`;
}

export function needText(view: QuestView): string {
    const joined = materialsText(view.materials);
    const items = joined.charAt(0).toUpperCase() + joined.slice(1);
    const cost = costText(view.estimatedTotalCostZar);
    return items ? `${items}. ${cost}.` : `${cost}.`;
}

/** "6 sessions, about 45 minutes each" */
export function timeText(view: QuestView): string {
    const sessions = toNumber(view.sessions);
    const noun = sessions === 1 ? "session" : "sessions";
    return `${sessions} ${noun}, about ${toNumber(view.minutesPerSession)} minutes each`;
}

/** Things an adult does or checks: steps first, then safety notes. */
export function adultHelpItems(view: QuestView): string[] {
    return [...view.adultSteps, ...view.safetyNotes];
}

export type ActionState = {
    /** The two buttons only show while the project is still a draft. */
    showButtons: boolean;
    /** Disabled while a request is on its way. */
    disabled: boolean;
};

export function actionState(
    status: QuestStatus,
    pending: boolean,
): ActionState {
    return { showButtons: status === "Draft", disabled: pending };
}

/** The line shown instead of the buttons once the project has moved on. */
export function statusNote(status: QuestStatus): string | undefined {
    switch (status) {
        case "AwaitingApproval":
            return "Sent! Your parent will check it.";
        case "Replaced":
            return "You asked for a new idea instead.";
        case "Approved":
            return "Your parent said yes! You can start soon.";
        case "Rejected":
            return "Your parent asked for a new idea.";
        case "Draft":
            return undefined;
    }
}

/** A rejected project points the child to a fresh start. */
export function showNewProjectLink(status: QuestStatus): boolean {
    return status === "Rejected";
}
