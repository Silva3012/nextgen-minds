"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { deleteEvidence } from "../api/evidenceCalls";
import { evidenceKey } from "./useMissionEvidence";

export function useRemoveEvidence(assignmentId: string, missionKey: string) {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: deleteEvidence,
        onSettled: () =>
            queryClient.invalidateQueries({
                queryKey: evidenceKey(assignmentId, missionKey),
            }),
    });
}
