import type { components } from "@/lib/api/schema";

export type PendingApproval = components["schemas"]["PendingApproval"];

/** The API sends whole numbers as `number | string`. */
function toNumber(value: number | string): number {
    return Number(value);
}

/** "6 sessions · about 45 minutes each" */
export function sessionsText(approval: PendingApproval): string {
    const sessions = toNumber(approval.sessions);
    const noun = sessions === 1 ? "session" : "sessions";
    return `${sessions} ${noun} · about ${toNumber(approval.minutesPerSession)} minutes each`;
}

/** "Materials about R45", rounded to whole rand. */
export function materialsCostText(rand: number | string): string {
    return `Materials about R${Math.round(toNumber(rand))}`;
}

/** "View all 6 missions" or "Hide the missions" */
export function missionsToggleText(count: number | string, open: boolean) {
    if (open) return "Hide the missions";
    const n = toNumber(count);
    return `View all ${n} ${n === 1 ? "mission" : "missions"}`;
}

/** "You help with: cutting fruit, adult nearby" (null when there is nothing to help with). */
export function helpText(steps: readonly string[]): string | null {
    const items = steps
        .map((s) => s.trim().replace(/\.$/, ""))
        .filter((s) => s.length > 0);
    return items.length > 0 ? `You help with: ${items.join(", ")}` : null;
}

export function minutesText(minutes: number | string): string {
    return `${toNumber(minutes)} min`;
}

export type Answer = "approve" | "reject";

/** The polite line after a parent answers. */
export function answeredText(answer: Answer, childName: string): string {
    return answer === "approve"
        ? `Approved. ${childName} can start soon.`
        : `${childName} will be asked for a new idea.`;
}

export const alreadyAnsweredText = "This project was already answered.";

export function waitingText(count: number): string {
    return `${count} waiting`;
}

/** The link on the parent home, or null when nothing is waiting. */
export function reviewLinkText(count: number): string | null {
    return count > 0 ? `${waitingText(count)} — review` : null;
}

export type AnswerOutcome =
    | { kind: "done" }
    | { kind: "already_answered" }
    | { kind: "not_found" }
    | { kind: "locked" }
    | { kind: "signed_out" }
    | { kind: "unknown" };

/** Maps the response to an outcome. 404 and 409 both mean the list is stale. */
export function toAnswerOutcome(
    status: number,
    lockedByKidMode: boolean,
): AnswerOutcome {
    if (status >= 200 && status < 300) return { kind: "done" };
    if (status === 409) return { kind: "already_answered" };
    if (status === 404) return { kind: "not_found" };
    if (status === 401) return { kind: "signed_out" };
    if (status === 403 && lockedByKidMode) return { kind: "locked" };
    return { kind: "unknown" };
}

/** What to tell the parent after an outcome, or undefined for none. */
export function noteForOutcome(
    outcome: AnswerOutcome,
    answer: Answer,
    childName: string,
): string | undefined {
    switch (outcome.kind) {
        case "done":
            return answeredText(answer, childName);
        case "already_answered":
        case "not_found":
            return alreadyAnsweredText;
        case "unknown":
            return "Something went wrong. Please try again.";
        case "locked":
        case "signed_out":
            return undefined;
    }
}
