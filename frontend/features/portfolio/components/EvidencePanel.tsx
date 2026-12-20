"use client";

import { useRef } from "react";
import { LoadingRegion } from "@/components/LoadingRegion";
import { Skeleton } from "@/components/Skeleton";
import { photoHint, canAddMore } from "../evidenceView";
import { problemOf } from "../evidenceProblems";
import { useMissionEvidence } from "../hooks/useMissionEvidence";
import { useRemoveEvidence } from "../hooks/useRemoveEvidence";
import { useUploadEvidence } from "../hooks/useUploadEvidence";
import { EvidenceList } from "./EvidenceList";
import { PhotoButton } from "./PhotoButton";
import { ReflectionField } from "./ReflectionField";
import { UploadStatus } from "./UploadStatus";
import { VoiceNote } from "./VoiceNote";
import { smallButton } from "./evidenceStyles";

type EvidencePanelProps = { assignmentId: string; missionKey: string };

/** "Show what you made": photo, voice note, what was added, and the reflection. */
export function EvidencePanel({
    assignmentId,
    missionKey,
}: Readonly<EvidencePanelProps>) {
    const query = useMissionEvidence(assignmentId, missionKey);
    const upload = useUploadEvidence(assignmentId, missionKey);
    const remove = useRemoveEvidence(assignmentId, missionKey);
    // Ask for fresh links at most once per answer from the API, so a storage outage cannot loop.
    const refreshedFor = useRef<number | null>(null);
    const refreshLinks = () => {
        if (refreshedFor.current === query.dataUpdatedAt) return;
        refreshedFor.current = query.dataUpdatedAt;
        void query.refetch();
    };

    if (query.isPending)
        return (
            <LoadingRegion
                label="Getting your work"
                className="flex flex-col gap-4"
            >
                <div className="grid grid-cols-2 gap-3">
                    <Skeleton className="h-[52px] rounded-full" />
                    <Skeleton className="h-[52px] rounded-full" />
                </div>
                <Skeleton className="h-24" />
            </LoadingRegion>
        );
    if (query.isError)
        return (
            <div role="alert" className="flex flex-wrap items-center gap-3">
                <span className="text-sm text-warning">
                    We can’t show your work right now.
                </span>
                <button
                    type="button"
                    onClick={() => void query.refetch()}
                    className={smallButton}
                >
                    Try again
                </button>
            </div>
        );

    const { items, reflection } = query.data;
    const busy = upload.isPending;
    const photoFull = !canAddMore(items, "Photo");

    return (
        <div className="flex flex-col gap-4">
            <div className="grid grid-cols-2 gap-3">
                <PhotoButton
                    disabled={busy || photoFull}
                    onPick={(file) =>
                        upload.send({ kind: "Photo", source: file })
                    }
                />
                <VoiceNote
                    disabled={busy || !canAddMore(items, "Audio")}
                    onKeep={(blob, contentType) =>
                        upload.send({
                            kind: "Audio",
                            source: blob,
                            contentType,
                        })
                    }
                />
            </div>
            <p id="photo-hint" className="text-sm text-muted">
                {photoFull
                    ? "That is 3 photos. Remove one to add more."
                    : photoHint}
            </p>
            <UploadStatus
                pending={busy}
                stage={upload.stage}
                error={upload.error}
                onRetry={upload.retry}
            />
            <EvidenceList
                items={items}
                removing={remove.isPending ? remove.variables : undefined}
                onRemove={(id) => remove.mutate(id)}
                onExpired={refreshLinks}
            />
            {remove.isError ? (
                <p role="alert" className="text-sm text-warning">
                    {problemOf(remove.error).message}
                </p>
            ) : null}
            <ReflectionField
                key={missionKey}
                assignmentId={assignmentId}
                missionKey={missionKey}
                saved={reflection}
            />
        </div>
    );
}
