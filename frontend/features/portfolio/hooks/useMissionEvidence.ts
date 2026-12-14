"use client";

import { useQuery } from "@tanstack/react-query";
import { getMissionEvidence } from "../api/evidenceCalls";

export const evidenceKey = (assignmentId: string, missionKey: string) =>
    ["evidence", assignmentId, missionKey] as const;

/** Read links last five minutes, so look again a little before that. Never kept once nobody is looking. */
const refreshEvery = 4 * 60 * 1000;

export function useMissionEvidence(assignmentId: string, missionKey: string) {
    return useQuery({
        queryKey: evidenceKey(assignmentId, missionKey),
        queryFn: () => getMissionEvidence(assignmentId, missionKey),
        refetchInterval: refreshEvery,
        gcTime: 0,
    });
}
