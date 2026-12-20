"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { childChoicesKey } from "@/features/child-session/hooks/useChildChoices";
import { addChild, listChildren, setChildPin } from "../api/childCalls";

export const childrenKey = ["children"] as const;

export function useChildren() {
    return useQuery({ queryKey: childrenKey, queryFn: listChildren });
}

export function useAddChild() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: addChild,
        onSuccess: (result) => {
            if (!result.ok) return;
            // The child picker lists children too, so it must not wait out its fresh window.
            return Promise.all([
                queryClient.invalidateQueries({ queryKey: childrenKey }),
                queryClient.invalidateQueries({ queryKey: childChoicesKey }),
            ]);
        },
    });
}

export function useSetChildPin() {
    return useMutation({ mutationFn: setChildPin });
}
