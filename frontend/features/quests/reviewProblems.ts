import { problemCode } from "@/features/families/problems";
import { genericMessage } from "./requestProblems";

export type ReviewError =
    /** The project already moved on (sent or replaced): look again. */
    | { kind: "changed" }
    | { kind: "limit"; message: string }
    | { kind: "signed_out" }
    | { kind: "unknown"; message: string };

const limitFallback =
    "That's all the new projects for today. Come back tomorrow!";

/** Turns a failed send or "new idea" response into something kind to show. */
export function toReviewError(status: number, body: unknown): ReviewError {
    if (status === 401) return { kind: "signed_out" };
    if (status === 409 || status === 404) {
        if (status === 409 && problemCode(body) !== "quest_not_draft")
            return { kind: "unknown", message: genericMessage };
        return { kind: "changed" };
    }
    if (status === 429) {
        const title =
            typeof body === "object" && body !== null && "title" in body
                ? (body as { title?: unknown }).title
                : undefined;
        return {
            kind: "limit",
            message:
                typeof title === "string" && title.trim().length > 0
                    ? title
                    : limitFallback,
        };
    }
    return { kind: "unknown", message: genericMessage };
}
