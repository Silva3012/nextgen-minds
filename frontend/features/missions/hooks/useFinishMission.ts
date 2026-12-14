"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { finishMission } from "../api/missionCalls";
import { assignmentKey } from "./useAssignment";

/** Finishing is safe to repeat. Whatever the answer, load the real state so the page matches it. */
export function useFinishMission(assignmentId: string) {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: (key: string) => finishMission(assignmentId, key),
        onSettled: () =>
            Promise.all([
                queryClient.invalidateQueries({
                    queryKey: assignmentKey(assignmentId),
                }),
                // The server may know about evidence this screen does not.
                queryClient.invalidateQueries({
                    queryKey: ["evidence", assignmentId],
                }),
            ]),
    });
}
