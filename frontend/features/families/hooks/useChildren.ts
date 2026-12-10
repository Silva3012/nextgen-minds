"use client";

import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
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
            if (result.ok)
                return queryClient.invalidateQueries({ queryKey: childrenKey });
        },
    });
}

export function useSetChildPin() {
    return useMutation({ mutationFn: setChildPin });
}
