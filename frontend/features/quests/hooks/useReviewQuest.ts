"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { regenerateQuest, sendQuest } from "../api/questReviewCalls";
import { questKey } from "./useQuest";

/** Sending and asking for a new idea. Both reload the project so the page shows its real state. */
export function useReviewQuest(id: string) {
    const queryClient = useQueryClient();
    const reload = () =>
        queryClient.invalidateQueries({ queryKey: questKey(id) });

    const send = useMutation({
        mutationFn: () => sendQuest(id),
        onSettled: reload,
    });
    const regenerate = useMutation({
        mutationFn: () => regenerateQuest(id),
        onSuccess: (outcome) => {
            if (!outcome.ok) void reload();
        },
    });
    return { send, regenerate };
}
