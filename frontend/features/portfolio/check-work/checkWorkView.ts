import type { components } from "@/lib/api/schema";

export type CheckWorkItem = components["schemas"]["CheckWorkItem"];
export type CheckWorkEvidence = CheckWorkItem["evidence"][number];

/** One row per finished mission. */
export function itemKey(item: CheckWorkItem): string {
    return `${item.assignmentId}:${item.missionKey}`;
}

export function photoAlt(item: CheckWorkItem): string {
    return `Photo of ${item.missionTitle}`;
}

export function voiceNoteLabel(
    item: CheckWorkItem,
    index: number,
    total: number,
) {
    return total > 1
        ? `Voice note ${index + 1} of ${item.missionTitle}`
        : `Voice note of ${item.missionTitle}`;
}

/** Photos and voice notes, each in the order the API sent them. */
export function splitEvidence(item: CheckWorkItem): {
    photos: CheckWorkEvidence[];
    voiceNotes: CheckWorkEvidence[];
} {
    return {
        photos: item.evidence.filter((e) => e.kind === "Photo"),
        voiceNotes: item.evidence.filter((e) => e.kind === "Audio"),
    };
}

/** "3 to check" for the page heading. */
export function toCheckText(count: number): string {
    return `${count} to check`;
}

export type ConfirmOutcome =
    | { kind: "done" }
    | { kind: "stale" }
    | { kind: "locked" }
    | { kind: "signed_out" }
    | { kind: "unknown" };

/**
 * Maps the confirm response. 404 and 409 mean the list is out of date (the mission is gone or
 * is not one that counts), so the item should leave the list too.
 */
export function toConfirmOutcome(
    status: number,
    lockedByKidMode: boolean,
): ConfirmOutcome {
    if (status >= 200 && status < 300) return { kind: "done" };
    if (status === 404 || status === 409) return { kind: "stale" };
    if (status === 401) return { kind: "signed_out" };
    if (status === 403 && lockedByKidMode) return { kind: "locked" };
    return { kind: "unknown" };
}

/** What to tell the parent after an outcome, or undefined for none. */
export function noteForConfirm(
    outcome: ConfirmOutcome,
    childName: string,
    missionTitle: string,
): string | undefined {
    switch (outcome.kind) {
        case "done":
            return `Confirmed ${childName}’s work on ${missionTitle}.`;
        case "stale":
            return "That mission could not be confirmed. The list was out of date.";
        case "unknown":
            return "Something went wrong. Please try again.";
        case "locked":
        case "signed_out":
            return undefined;
    }
}
