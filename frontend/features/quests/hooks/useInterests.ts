"use client";

import { useQuery } from "@tanstack/react-query";
import { getInterests } from "../api/questRequestCalls";

/** The server's list of pickable interests. It rarely changes, so it is loaded once. */
export function useInterests() {
    return useQuery({
        queryKey: ["quest-request-interests"],
        queryFn: getInterests,
        staleTime: Infinity,
    });
}
