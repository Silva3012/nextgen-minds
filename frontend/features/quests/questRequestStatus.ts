import type { components } from "@/lib/api/schema";

export type QuestRequestStatus =
    components["schemas"]["QuestRequestStatusResponse"];

/** What a status check came back with. Expected failures are values; only network errors throw. */
export type StatusOutcome =
    | { kind: "found"; request: QuestRequestStatus }
    | { kind: "not_found" }
    | { kind: "signed_out" };

export type StatusView =
    | { kind: "loading" }
    | { kind: "making" }
    | { kind: "ready" }
    | { kind: "failed"; message: string }
    | { kind: "not_found" }
    | { kind: "signed_out" };

export const POLL_INTERVAL_MS = 1500;

export const failedFallback = "We couldn't make this project. Let's try again.";

/** Keep asking while the project is waiting or being made; stop on anything final. */
export function pollInterval(
    outcome: StatusOutcome | undefined,
): number | false {
    if (outcome?.kind !== "found") return outcome ? false : POLL_INTERVAL_MS;
    const { status } = outcome.request;
    return status === "Queued" || status === "Generating"
        ? POLL_INTERVAL_MS
        : false;
}

export function toStatusView(outcome: StatusOutcome | undefined): StatusView {
    if (!outcome) return { kind: "loading" };
    if (outcome.kind !== "found") return { kind: outcome.kind };
    const { status, failureMessage } = outcome.request;
    switch (status) {
        case "Queued":
        case "Generating":
            return { kind: "making" };
        case "Ready":
            return { kind: "ready" };
        case "Failed":
            return {
                kind: "failed",
                message: failureMessage?.trim() || failedFallback,
            };
    }
}
