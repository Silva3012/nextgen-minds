"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { confirmMission, listCheckWork } from "../api/checkWorkCalls";

export const checkWorkKey = ["check-work"] as const;

/** Photo and voice links last 5 minutes (D-028), so reload the list before they expire. */
const linkLifetimeSafeMs = 4 * 60 * 1000;

export function useCheckWork() {
    return useQuery({
        queryKey: checkWorkKey,
        queryFn: listCheckWork,
        staleTime: linkLifetimeSafeMs,
        refetchInterval: linkLifetimeSafeMs,
    });
}

/** Confirm one finished mission, then reload the list so it shows the real state. */
export function useConfirmMission() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: confirmMission,
        onSettled: () =>
            queryClient.invalidateQueries({ queryKey: checkWorkKey }),
    });
}
