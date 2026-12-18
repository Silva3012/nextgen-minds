import { problemCode } from "@/features/families/problems";
import { genericMessage, toLimitMessage } from "./requestProblems";

export type ReviewError =
    /** The project already moved on (sent or replaced): look again. */
    | { kind: "changed" }
    | { kind: "limit"; message: string }
    | { kind: "signed_out" }
    | { kind: "unknown"; message: string };

/** Turns a failed send or "new idea" response into something kind to show. */
export function toReviewError(status: number, body: unknown): ReviewError {
    if (status === 401) return { kind: "signed_out" };
    if (status === 409 || status === 404) {
        if (status === 409 && problemCode(body) !== "quest_not_draft")
            return { kind: "unknown", message: genericMessage };
        return { kind: "changed" };
    }
    if (status === 429) return { kind: "limit", message: toLimitMessage(body) };
    return { kind: "unknown", message: genericMessage };
}
