"use client";

import { useEffect, useRef, useState, useSyncExternalStore } from "react";
import { plainType } from "../api/uploadEvidence";
import { maxAudioBytes, maxRecordingSeconds } from "../evidenceView";
import { pickRecorderType } from "../recorderTypes";

export type Recording = { blob: Blob; url: string; contentType: string };
export type RecorderState = "idle" | "recording" | "recorded";
export type RecorderProblem = "denied" | "too_big" | "failed";

const noop = () => () => undefined;

function canRecord(): boolean {
    return (
        typeof MediaRecorder !== "undefined" &&
        typeof navigator !== "undefined" &&
        Boolean(navigator.mediaDevices?.getUserMedia) &&
        pickRecorderType((t) => MediaRecorder.isTypeSupported(t)) !== undefined
    );
}

/** Records a voice note with MediaRecorder, stopping by itself at 60 seconds. */
export function useVoiceRecorder() {
    const supported = useSyncExternalStore(noop, canRecord, () => false);
    const [state, setState] = useState<RecorderState>("idle");
    const [seconds, setSeconds] = useState(0);
    const [recording, setRecording] = useState<Recording | null>(null);
    const [problem, setProblem] = useState<RecorderProblem | null>(null);
    const recorder = useRef<MediaRecorder | null>(null);
    const stream = useRef<MediaStream | null>(null);
    const timer = useRef<ReturnType<typeof setInterval> | null>(null);
    const url = useRef<string | null>(null);
    const mounted = useRef(true);

    const release = () => {
        if (timer.current) clearInterval(timer.current);
        timer.current = null;
        stream.current?.getTracks().forEach((track) => track.stop());
        stream.current = null;
    };
    const dropUrl = () => {
        if (url.current) URL.revokeObjectURL(url.current);
        url.current = null;
    };

    // Only cleanup: let go of the microphone and the playback link when the child leaves.
    useEffect(() => {
        mounted.current = true;
        return () => {
            mounted.current = false;
            if (recorder.current?.state === "recording") {
                recorder.current.onstop = null;
                recorder.current.stop();
            }
            release();
            dropUrl();
        };
    }, []);

    const start = async () => {
        if (state === "recording") return;
        setProblem(null);
        try {
            const media = await navigator.mediaDevices.getUserMedia({
                audio: true,
            });
            stream.current = media;
            if (!mounted.current) {
                release();
                return;
            }
            const type = pickRecorderType((t) =>
                MediaRecorder.isTypeSupported(t),
            );
            const rec = new MediaRecorder(
                media,
                type ? { mimeType: type } : {},
            );
            const chunks: Blob[] = [];
            recorder.current = rec;
            rec.ondataavailable = (e) => chunks.push(e.data);
            rec.onstop = () => {
                release();
                const contentType = plainType(rec.mimeType || type || "");
                const blob = new Blob(chunks, { type: contentType });
                if (blob.size > maxAudioBytes) {
                    setProblem("too_big");
                    setState("idle");
                    return;
                }
                dropUrl();
                url.current = URL.createObjectURL(blob);
                setRecording({ blob, url: url.current, contentType });
                setState("recorded");
            };
            rec.start();
            setSeconds(0);
            setState("recording");
            const startedAt = Date.now();
            timer.current = setInterval(() => {
                const elapsed = Math.floor((Date.now() - startedAt) / 1000);
                setSeconds(Math.min(elapsed, maxRecordingSeconds));
                if (elapsed >= maxRecordingSeconds && rec.state === "recording")
                    rec.stop();
            }, 1000);
        } catch (error) {
            release();
            setProblem(
                error instanceof DOMException &&
                    (error.name === "NotAllowedError" ||
                        error.name === "SecurityError")
                    ? "denied"
                    : "failed",
            );
        }
    };

    const stop = () => {
        if (recorder.current?.state === "recording") recorder.current.stop();
    };

    const discard = () => {
        dropUrl();
        setRecording(null);
        setSeconds(0);
        setState("idle");
    };

    return {
        supported,
        state,
        seconds,
        recording,
        problem,
        start,
        stop,
        discard,
    };
}
