import { resizePhoto } from "../imageResize";
import { EvidenceError, unknownProblem, problemOf } from "../evidenceProblems";
import {
    maxAudioBytes,
    maxPhotoBytes,
    type EvidenceKind,
} from "../evidenceView";
import {
    confirmUpload,
    deleteEvidence,
    putToStorage,
    requestUploadUrl,
} from "./evidenceCalls";

export type UploadStage = "preparing" | "sending" | "saving";

export type UploadJob = {
    assignmentId: string;
    missionKey: string;
    kind: EvidenceKind;
    /** The picked photo, or the recorded audio. */
    source: Blob;
    /** Plain media type of a recording, such as "audio/webm". Photos are always JPEG. */
    contentType?: string;
};

/** "audio/webm;codecs=opus" becomes "audio/webm". */
export function plainType(type: string): string {
    return (type.split(";")[0] ?? "").trim().toLowerCase();
}

async function prepare(job: UploadJob): Promise<{ blob: Blob; type: string }> {
    if (job.kind === "Photo") {
        return { blob: await resizePhoto(job.source), type: "image/jpeg" };
    }
    return {
        blob: job.source,
        type: plainType(job.contentType ?? job.source.type),
    };
}

/**
 * Photo or voice note: shrink (photos), ask for a link, send to storage, confirm.
 * If it fails after the link was made, the half-made item is removed so it
 * does not use up one of the child's places.
 */
export async function uploadEvidence(
    job: UploadJob,
    onStage: (stage: UploadStage) => void,
): Promise<void> {
    onStage("preparing");
    const { blob, type } = await prepare(job).catch(() => {
        throw new EvidenceError(unknownProblem);
    });
    const limit = job.kind === "Photo" ? maxPhotoBytes : maxAudioBytes;
    if (blob.size > limit) throw new EvidenceError(unknownProblem);

    const target = await requestUploadUrl({
        assignmentId: job.assignmentId,
        missionKey: job.missionKey,
        kind: job.kind,
        contentType: type,
        sizeBytes: blob.size,
    });
    try {
        onStage("sending");
        await putToStorage(target, new Blob([blob], { type }));
        onStage("saving");
        await confirmUpload(target.evidenceId);
    } catch (error) {
        await deleteEvidence(target.evidenceId).catch(() => undefined);
        throw new EvidenceError(problemOf(error));
    }
}
