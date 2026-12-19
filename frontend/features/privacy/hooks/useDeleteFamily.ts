"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { deleteFamily } from "../api/deleteCalls";

/** Deletes the family. On success every cached query is dropped so nothing of the old family stays on screen. */
export function useDeleteFamily() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: deleteFamily,
        onSuccess: (outcome) => {
            if (outcome.ok) queryClient.clear();
        },
    });
}
