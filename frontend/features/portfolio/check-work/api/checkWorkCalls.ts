import { browserApi } from "@/features/families/api/browserClient";
import { toAdultLock } from "@/features/families/problems";
import {
    toConfirmOutcome,
    type CheckWorkItem,
    type ConfirmOutcome,
} from "../checkWorkView";

export type CheckWorkOutcome =
    | { kind: "list"; items: CheckWorkItem[] }
    | { kind: "locked" }
    | { kind: "signed_out" };

export async function listCheckWork(): Promise<CheckWorkOutcome> {
    const { data, response, error } =
        await browserApi.GET("/parent/check-work");
    if (data) return { kind: "list", items: data };
    if (response.status === 401) return { kind: "signed_out" };
    if (toAdultLock(response.status, error)) return { kind: "locked" };
    throw new Error(`Listing work to check failed (${response.status})`);
}

export async function confirmMission(input: {
    assignmentId: string;
    missionKey: string;
}): Promise<ConfirmOutcome> {
    const { response, error } = await browserApi.POST(
        "/parent/check-work/confirm",
        { body: input },
    );
    return toConfirmOutcome(
        response.status,
        toAdultLock(response.status, error) !== undefined,
    );
}
