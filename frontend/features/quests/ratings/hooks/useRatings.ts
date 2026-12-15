"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { listRatings, saveRating } from "../api/ratingCalls";

export const ratingsKey = ["parent-ratings"] as const;

export function useRatings() {
    return useQuery({ queryKey: ratingsKey, queryFn: listRatings });
}

/** Save one rating, then reload the list so it shows the real state. */
export function useSaveRating() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: saveRating,
        onSettled: () =>
            queryClient.invalidateQueries({ queryKey: ratingsKey }),
    });
}
