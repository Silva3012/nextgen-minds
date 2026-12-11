import { browserApi } from "@/features/families/api/browserClient";
import {
    toQuestRequestError,
    type QuestRequestError,
} from "../requestProblems";
import type { Interest } from "../interests";
import type { StatusOutcome } from "../questRequestStatus";

export type NewProjectInput = {
    interests: string[];
    noticed?: string;
    sessions: number;
    minutesPerSession: number;
};

export type CreateOutcome =
    { ok: true; id: string } | { ok: false; error: QuestRequestError };

export async function createQuestRequest(
    input: NewProjectInput,
): Promise<CreateOutcome> {
    const { data, response, error } = await browserApi.POST("/quest-requests", {
        body: input,
    });
    if (data) return { ok: true, id: data.id };
    return { ok: false, error: toQuestRequestError(response.status, error) };
}

export async function getQuestRequestStatus(
    id: string,
): Promise<StatusOutcome> {
    const { data, response } = await browserApi.GET("/quest-requests/{id}", {
        params: { path: { id } },
    });
    if (data) return { kind: "found", request: data };
    if (response.status === 404) return { kind: "not_found" };
    if (response.status === 401) return { kind: "signed_out" };
    throw new Error(`Checking the project failed (${response.status})`);
}

export async function getInterests(): Promise<Interest[]> {
    const { data, response } = await browserApi.GET(
        "/quest-requests/interests",
    );
    if (data) return data;
    throw new Error(`Loading the interests failed (${response.status})`);
}
