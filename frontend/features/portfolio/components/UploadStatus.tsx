import type { UploadStage } from "../api/uploadEvidence";
import { problemOf } from "../evidenceProblems";
import { smallButton } from "./evidenceStyles";

type UploadStatusProps = {
    pending: boolean;
    stage: UploadStage;
    error: unknown;
    onRetry: () => void;
};

const stageText: Record<UploadStage, string> = {
    preparing: "Getting it ready…",
    sending: "Sending…",
    saving: "Saving…",
};
const stageStep: Record<UploadStage, number> = {
    preparing: 1,
    sending: 2,
    saving: 3,
};

/** Progress while an upload runs, and a kind message with Try again when it fails. */
export function UploadStatus({
    pending,
    stage,
    error,
    onRetry,
}: Readonly<UploadStatusProps>) {
    if (pending)
        return (
            <div role="status" className="flex flex-col gap-2 text-sm">
                <span>{stageText[stage]}</span>
                <progress
                    max={3}
                    value={stageStep[stage]}
                    aria-label="Sending your work"
                    className="h-2 w-full accent-accent"
                />
            </div>
        );
    if (!error) return null;
    const problem = problemOf(error);
    return (
        <div role="alert" className="flex flex-wrap items-center gap-3">
            <span className="text-sm text-warning">{problem.message}</span>
            {problem.retry ? (
                <button type="button" onClick={onRetry} className={smallButton}>
                    Try again
                </button>
            ) : null}
        </div>
    );
}
