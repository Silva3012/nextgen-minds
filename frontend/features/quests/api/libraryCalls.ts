import { browserApi } from "@/features/families/api/browserClient";
import type { LibraryOffer } from "../libraryOffer";
import {
    toQuestRequestError,
    type QuestRequestError,
} from "../requestProblems";
import type { NewProjectInput } from "./questRequestCalls";

export type MatchOutcome =
    | { kind: "offer"; offer: LibraryOffer }
    | { kind: "none" }
    | { kind: "error"; error: QuestRequestError };

export type UseOutcome =
    | { kind: "copied"; questId: string }
    /** The Quest is gone or no longer fits: quietly ask for a new one instead. */
    | { kind: "fallback" }
    | { kind: "error"; error: QuestRequestError };

export async function matchLibraryQuest(
    input: NewProjectInput,
): Promise<MatchOutcome> {
    const { data, response, error } = await browserApi.POST(
        "/quest-library/match",
        { body: input },
    );
    if (data) return { kind: "offer", offer: data };
    if (response.status === 204) return { kind: "none" };
    return {
        kind: "error",
        error: toQuestRequestError(response.status, error),
    };
}

export async function copyLibraryQuest(
    libraryQuestId: string,
    input: NewProjectInput,
): Promise<UseOutcome> {
    const { data, response, error } = await browserApi.POST(
        "/quest-library/{libraryQuestId}/use",
        {
            params: { path: { libraryQuestId } },
            body: {
                interests: input.interests,
                sessions: input.sessions,
                minutesPerSession: input.minutesPerSession,
            },
        },
    );
    if (data) return { kind: "copied", questId: data.questId };
    if (response.status === 404 || response.status === 409)
        return { kind: "fallback" };
    return {
        kind: "error",
        error: toQuestRequestError(response.status, error),
    };
}
