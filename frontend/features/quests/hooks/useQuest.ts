"use client";

import { useQuery } from "@tanstack/react-query";
import { getQuest } from "../api/questReviewCalls";

export const questKey = (id: string) => ["quest", id] as const;

export function useQuest(id: string) {
    return useQuery({ queryKey: questKey(id), queryFn: () => getQuest(id) });
}
