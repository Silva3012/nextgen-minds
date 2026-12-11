"use client";

import { useQuery } from "@tanstack/react-query";
import { getQuestRequestStatus } from "../api/questRequestCalls";
import { pollInterval, toStatusView } from "../questRequestStatus";

/** Checks a project request every 1.5 seconds until it is Ready or Failed. */
export function useQuestRequestStatus(id: string) {
    const query = useQuery({
        queryKey: ["quest-request", id],
        queryFn: () => getQuestRequestStatus(id),
        refetchInterval: (q) => pollInterval(q.state.data),
    });
    return { view: toStatusView(query.data), query };
}
