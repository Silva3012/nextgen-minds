import {
    fieldCode,
    problemCode,
    slowDownMessage,
} from "@/features/families/problems";

export type RequestField = "interests" | "noticed" | "time";

export type QuestRequestError =
    | { kind: "fields"; fields: Partial<Record<RequestField, string>> }
    | { kind: "limit"; message: string }
    | { kind: "signed_out" }
    | { kind: "unknown" };

export const genericMessage = "Something went wrong. Please try again.";

const fieldCodeMessages: Record<string, string> = {
    interests_required:
        "Pick something you like, or tell us something you noticed.",
    interests_too_many: "You can pick up to 3.",
    interest_unknown: "We don't know that one. Pick from the list.",
    noticed_too_long: "Make it a bit shorter: 100 letters at most.",
    noticed_not_allowed:
        "Let's pick something safer to build. Try different words.",
    sessions_out_of_range: "Choose between 3 and 10 sessions.",
    minutes_out_of_range: "Choose between 15 and 90 minutes.",
};

export const dailyLimitMessage =
    "That's all the new projects for today. Come back tomorrow!";

/** Friendly text per 429 code, used when the server sends no title. */
const limitMessages: Record<string, string> = {
    daily_limit_reached: dailyLimitMessage,
    family_daily_limit_reached: dailyLimitMessage,
    too_many_requests: slowDownMessage,
    monthly_cap_reached:
        "We can't make new projects right now. Please try again later.",
};

const fieldNames = ["interests", "noticed", "sessions", "minutesPerSession"];

function fieldOf(name: string): RequestField | undefined {
    switch (name.toLowerCase()) {
        case "interests":
            return "interests";
        case "noticed":
            return "noticed";
        case "sessions":
        case "minutespersession":
            return "time";
        default:
            return undefined;
    }
}

function record(value: unknown): Record<string, unknown> | undefined {
    return typeof value === "object" && value !== null
        ? (value as Record<string, unknown>)
        : undefined;
}

/** Kind text for a 429 body: the server's own title (already kind), then our text for the code, then the daily-limit text. */
export function toLimitMessage(body: unknown): string {
    const title = record(body)?.title;
    if (typeof title === "string" && title.trim().length > 0) return title;
    const code = problemCode(body);
    return (code ? limitMessages[code] : undefined) ?? dailyLimitMessage;
}

/** Turns a failed "new project" response into kind messages the form can show. */
export function toQuestRequestError(
    status: number,
    body: unknown,
): QuestRequestError {
    if (status === 401) return { kind: "signed_out" };

    if (status === 429) return { kind: "limit", message: toLimitMessage(body) };

    if (status === 400) {
        const fields: Partial<Record<RequestField, string>> = {};
        for (const name of fieldNames) {
            const code = fieldCode(body, name);
            const field = fieldOf(name);
            if (field && code)
                fields[field] = fieldCodeMessages[code] ?? genericMessage;
        }
        if (Object.keys(fields).length > 0) return { kind: "fields", fields };
    }

    return { kind: "unknown" };
}
