import { browserApi } from "@/features/families/api/browserClient";
import { problemCode } from "@/features/families/problems";
import type { AssignmentView } from "../missionView";

export type AssignmentOutcome =
    | { kind: "found"; assignment: AssignmentView }
    | { kind: "not_found" }
    | { kind: "signed_out" };

export type FinishOutcome =
    | { kind: "done" }
    /** The mission has no photo or voice note yet. */
    | { kind: "evidence_required" }
    /** An earlier mission is not finished yet: look at the real state again. */
    | { kind: "locked" }
    | { kind: "not_found" }
    | { kind: "signed_out" };

export type StartOutcome =
    | { kind: "found"; assignmentId: string }
    | { kind: "not_found" }
    | { kind: "signed_out" };

export async function getAssignment(id: string): Promise<AssignmentOutcome> {
    const { data, response } = await browserApi.GET("/assignments/{id}", {
        params: { path: { id } },
    });
    if (data) return { kind: "found", assignment: data };
    if (response.status === 404) return { kind: "not_found" };
    if (response.status === 401) return { kind: "signed_out" };
    throw new Error(`Reading the missions failed (${response.status})`);
}

export async function finishMission(
    id: string,
    key: string,
): Promise<FinishOutcome> {
    const { response, error } = await browserApi.POST(
        "/assignments/{id}/missions/{key}/complete",
        { params: { path: { id, key } } },
    );
    if (response.status === 204) return { kind: "done" };
    if (response.status === 409)
        return problemCode(error) === "evidence_required"
            ? { kind: "evidence_required" }
            : { kind: "locked" };
    if (response.status === 404) return { kind: "not_found" };
    if (response.status === 401) return { kind: "signed_out" };
    throw new Error(`Finishing the mission failed (${response.status})`);
}

export async function findAssignmentForQuest(
    questId: string,
): Promise<StartOutcome> {
    const { data, response } = await browserApi.GET(
        "/assignments/by-quest/{questId}",
        { params: { path: { questId } } },
    );
    if (data) return { kind: "found", assignmentId: data.assignmentId };
    if (response.status === 404) return { kind: "not_found" };
    if (response.status === 401) return { kind: "signed_out" };
    throw new Error(`Finding the missions failed (${response.status})`);
}
