import { browserApi } from "@/features/families/api/browserClient";
import { toReviewError, type ReviewError } from "../reviewProblems";
import type { QuestView } from "../questView";

export type QuestOutcome =
    | { kind: "found"; quest: QuestView }
    | { kind: "not_found" }
    | { kind: "signed_out" };

export type SendOutcome = { ok: true } | { ok: false; error: ReviewError };

export type RegenerateOutcome =
    { ok: true; requestId: string } | { ok: false; error: ReviewError };

export async function getQuest(id: string): Promise<QuestOutcome> {
    const { data, response } = await browserApi.GET("/quests/{id}", {
        params: { path: { id } },
    });
    if (data) return { kind: "found", quest: data };
    if (response.status === 404) return { kind: "not_found" };
    if (response.status === 401) return { kind: "signed_out" };
    throw new Error(`Reading the project failed (${response.status})`);
}

export async function sendQuest(id: string): Promise<SendOutcome> {
    const { response, error } = await browserApi.POST("/quests/{id}/send", {
        params: { path: { id } },
    });
    if (response.ok) return { ok: true };
    return { ok: false, error: toReviewError(response.status, error) };
}

export async function regenerateQuest(id: string): Promise<RegenerateOutcome> {
    const { data, response, error } = await browserApi.POST(
        "/quests/{id}/regenerate",
        { params: { path: { id } } },
    );
    if (data) return { ok: true, requestId: data.id };
    return { ok: false, error: toReviewError(response.status, error) };
}
