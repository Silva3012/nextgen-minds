"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { answerApproval, listApprovals } from "../api/approvalCalls";

export const approvalsKey = ["approvals"] as const;

export function useApprovals() {
    return useQuery({ queryKey: approvalsKey, queryFn: listApprovals });
}

/** Approve or ask for a new idea. Always reloads the list so it shows the real state. */
export function useAnswerApproval() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: answerApproval,
        onSettled: () =>
            queryClient.invalidateQueries({ queryKey: approvalsKey }),
    });
}
