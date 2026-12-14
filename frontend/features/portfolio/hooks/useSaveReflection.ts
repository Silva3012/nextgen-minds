"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { saveReflection } from "../api/evidenceCalls";
import { evidenceKey } from "./useMissionEvidence";

export function useSaveReflection(assignmentId: string, missionKey: string) {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: (text: string) =>
            saveReflection(assignmentId, missionKey, text),
        onSuccess: (outcome) =>
            outcome.kind === "saved"
                ? queryClient.invalidateQueries({
                      queryKey: evidenceKey(assignmentId, missionKey),
                  })
                : undefined,
    });
}
