"use client";

import { useQuery } from "@tanstack/react-query";
import { getAssignment } from "../api/missionCalls";

export const assignmentKey = (id: string) => ["assignment", id] as const;

export function useAssignment(id: string) {
    return useQuery({
        queryKey: assignmentKey(id),
        queryFn: () => getAssignment(id),
    });
}
