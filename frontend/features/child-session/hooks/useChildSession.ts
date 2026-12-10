"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { endChildSession, startChildSession } from "../api/childSessionCalls";

export function useStartChildSession() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: startChildSession,
        onSuccess: () => queryClient.clear(),
    });
}

export function useEndChildSession() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: endChildSession,
        onSuccess: () => queryClient.clear(),
    });
}
