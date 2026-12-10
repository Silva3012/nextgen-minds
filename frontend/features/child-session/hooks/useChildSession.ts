"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { endChildSession, startChildSession } from "../api/childSessionCalls";

export function useStartChildSession() {
    return useMutation({ mutationFn: startChildSession });
}

export function useEndChildSession() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: endChildSession,
        onSuccess: () => queryClient.clear(),
    });
}
