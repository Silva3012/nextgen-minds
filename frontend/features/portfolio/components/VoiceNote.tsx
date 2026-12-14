"use client";

import { useVoiceRecorder } from "../hooks/useVoiceRecorder";
import { clockText, maxRecordingSeconds } from "../evidenceView";
import { addButton, primarySmallButton, smallButton } from "./evidenceStyles";

type VoiceNoteProps = {
    disabled: boolean;
    onKeep: (blob: Blob, contentType: string) => void;
};

const problems = {
    denied: "We need the microphone to record. Ask a grown-up to allow it.",
    too_big: "That one is too long. Try a shorter one.",
    failed: "We could not record. Please try again.",
} as const;

/** Record, listen back, then Keep or Remove. Nothing renders when this browser cannot record. */
export function VoiceNote({ disabled, onKeep }: Readonly<VoiceNoteProps>) {
    const rec = useVoiceRecorder();
    if (!rec.supported) return null;
    const { recording } = rec;

    if (rec.state === "recording")
        return (
            <div className="col-span-2 flex flex-wrap items-center gap-3 rounded-card-sm border-2 border-create p-3">
                <span role="timer" className="text-sm font-semibold">
                    Recording {clockText(rec.seconds)} /{" "}
                    {clockText(maxRecordingSeconds)}
                </span>
                <button
                    type="button"
                    onClick={rec.stop}
                    className={primarySmallButton}
                >
                    Stop
                </button>
            </div>
        );

    if (rec.state === "recorded" && recording)
        return (
            <div className="col-span-2 flex flex-col gap-3 rounded-card-sm border border-input-border p-3">
                <audio
                    controls
                    src={recording.url}
                    aria-label="Your voice note"
                    className="w-full"
                />
                <div className="flex flex-wrap gap-3">
                    <button
                        type="button"
                        disabled={disabled}
                        onClick={() => {
                            onKeep(recording.blob, recording.contentType);
                            rec.discard();
                        }}
                        className={primarySmallButton}
                    >
                        Keep
                    </button>
                    <button
                        type="button"
                        onClick={rec.discard}
                        className={smallButton}
                    >
                        Remove
                    </button>
                </div>
            </div>
        );

    return (
        <>
            <button
                type="button"
                disabled={disabled}
                onClick={() => void rec.start()}
                className={addButton}
            >
                <svg
                    width="24"
                    height="24"
                    viewBox="0 0 24 24"
                    fill="none"
                    stroke="currentColor"
                    strokeWidth="2"
                    strokeLinecap="round"
                    aria-hidden="true"
                >
                    <rect x="9" y="3" width="6" height="11" rx="3" />
                    <path d="M5 11a7 7 0 0 0 14 0M12 18v3" />
                </svg>
                Voice note
            </button>
            {rec.problem ? (
                <p role="alert" className="col-span-2 text-sm text-warning">
                    {problems[rec.problem]}
                </p>
            ) : null}
        </>
    );
}
