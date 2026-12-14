import { browserApi } from "@/features/families/api/browserClient";
import type { components } from "@/lib/api/schema";
import {
    EvidenceError,
    toEvidenceProblem,
    unknownProblem,
} from "../evidenceProblems";
import type { EvidenceKind, MissionEvidence } from "../evidenceView";

export type UploadTarget = components["schemas"]["UploadUrlResponse"];

type UploadRequest = {
    assignmentId: string;
    missionKey: string;
    kind: EvidenceKind;
    contentType: string;
    sizeBytes: number;
};

export type ReflectionOutcome =
    { kind: "saved" } | { kind: "rejected"; code: string | undefined };

function fail(status: number, body: unknown): never {
    throw new EvidenceError(toEvidenceProblem(status, body));
}

export async function getMissionEvidence(
    assignmentId: string,
    key: string,
): Promise<MissionEvidence> {
    const { data, response, error } = await browserApi.GET(
        "/assignments/{assignmentId}/missions/{key}/evidence",
        { params: { path: { assignmentId, key } } },
    );
    if (data) return data;
    return fail(response.status, error);
}

export async function requestUploadUrl(
    body: UploadRequest,
): Promise<UploadTarget> {
    const { data, response, error } = await browserApi.POST(
        "/evidence/upload-url",
        { body },
    );
    if (data) return data;
    return fail(response.status, error);
}

/** Straight to Blob Storage with exactly the headers the API signed. No cookies, nothing else. */
export async function putToStorage(
    target: UploadTarget,
    blob: Blob,
): Promise<void> {
    let response: Response;
    try {
        response = await fetch(target.uploadUrl, {
            method: "PUT",
            headers: target.headers,
            body: blob,
            credentials: "omit",
        });
    } catch {
        throw new EvidenceError(unknownProblem);
    }
    if (!response.ok) throw new EvidenceError(unknownProblem);
}

export async function confirmUpload(evidenceId: string): Promise<void> {
    const { response, error } = await browserApi.POST(
        "/evidence/{id}/confirm",
        {
            params: { path: { id: evidenceId } },
        },
    );
    if (!response.ok) fail(response.status, error);
}

export async function deleteEvidence(evidenceId: string): Promise<void> {
    const { response, error } = await browserApi.DELETE("/evidence/{id}", {
        params: { path: { id: evidenceId } },
    });
    if (!response.ok) fail(response.status, error);
}

export async function saveReflection(
    assignmentId: string,
    key: string,
    text: string,
): Promise<ReflectionOutcome> {
    const { response, error } = await browserApi.PUT(
        "/assignments/{assignmentId}/missions/{key}/reflection",
        {
            params: { path: { assignmentId, key } },
            body: { text },
        },
    );
    if (response.ok) return { kind: "saved" };
    if (response.status === 400) {
        const codes = (error as { fieldCodes?: Record<string, unknown> })
            ?.fieldCodes;
        const code = codes?.text;
        return {
            kind: "rejected",
            code: typeof code === "string" ? code : undefined,
        };
    }
    return fail(response.status, error);
}
