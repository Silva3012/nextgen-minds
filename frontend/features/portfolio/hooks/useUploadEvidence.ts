"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { useRef, useState } from "react";
import {
    uploadEvidence,
    type UploadJob,
    type UploadStage,
} from "../api/uploadEvidence";
import { evidenceKey } from "./useMissionEvidence";

export type SendInput = Pick<UploadJob, "kind" | "source" | "contentType">;

/**
 * One upload at a time for a mission. A second tap while one is running does nothing,
 * and `retry` sends the same picked file again after a failure.
 */
export function useUploadEvidence(assignmentId: string, missionKey: string) {
    const queryClient = useQueryClient();
    const [stage, setStage] = useState<UploadStage>("preparing");
    const busy = useRef(false);
    const mutation = useMutation({
        mutationFn: (input: SendInput) =>
            uploadEvidence({ assignmentId, missionKey, ...input }, setStage),
        onSettled: async () => {
            busy.current = false;
            await queryClient.invalidateQueries({
                queryKey: evidenceKey(assignmentId, missionKey),
            });
        },
    });

    const send = (input: SendInput) => {
        if (busy.current) return;
        busy.current = true;
        mutation.mutate(input);
    };

    return {
        send,
        retry: () => {
            if (mutation.variables) send(mutation.variables);
        },
        stage,
        isPending: mutation.isPending,
        error: mutation.error,
        reset: mutation.reset,
    };
}
