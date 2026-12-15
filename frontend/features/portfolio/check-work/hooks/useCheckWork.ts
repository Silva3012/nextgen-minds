"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { confirmMission, listCheckWork } from "../api/checkWorkCalls";

export const checkWorkKey = ["check-work"] as const;

export function useCheckWork() {
    return useQuery({ queryKey: checkWorkKey, queryFn: listCheckWork });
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
