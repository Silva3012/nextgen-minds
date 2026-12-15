"use client";

import { useQuery } from "@tanstack/react-query";
import { browserApi } from "@/features/families/api/browserClient";

/** One child's levels and badges for the parent's list. Failing quietly is up to the caller (isError). */
export function useChildProgress(childId: string) {
    return useQuery({
        queryKey: ["child-progress", childId],
        queryFn: async () => {
            const { data, response } = await browserApi.GET(
                "/parent/children/{childId}/progress",
                { params: { path: { childId } } },
            );
            if (!data)
                throw new Error(`Loading progress failed (${response.status})`);
            return data;
        },
        retry: false,
    });
}
