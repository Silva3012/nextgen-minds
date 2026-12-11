import { browserApi } from "@/features/families/api/browserClient";
import { toAdultLock } from "@/features/families/problems";
import {
    toAnswerOutcome,
    type Answer,
    type AnswerOutcome,
    type PendingApproval,
} from "../approvalView";

export type ApprovalsOutcome =
    | { kind: "list"; approvals: PendingApproval[] }
    | { kind: "locked" }
    | { kind: "signed_out" };

export async function listApprovals(): Promise<ApprovalsOutcome> {
    const { data, response, error } = await browserApi.GET("/approvals");
    if (data) return { kind: "list", approvals: data };
    if (response.status === 401) return { kind: "signed_out" };
    if (toAdultLock(response.status, error)) return { kind: "locked" };
    throw new Error(`Listing approvals failed (${response.status})`);
}

export async function answerApproval(input: {
    questId: string;
    answer: Answer;
}): Promise<AnswerOutcome> {
    const path = { params: { path: { questId: input.questId } } };
    const { response, error } =
        input.answer === "approve"
            ? await browserApi.POST("/approvals/{questId}/approve", path)
            : await browserApi.POST("/approvals/{questId}/reject", path);
    return toAnswerOutcome(
        response.status,
        toAdultLock(response.status, error) !== undefined,
    );
}
