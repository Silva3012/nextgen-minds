"use client";

import { useQuery } from "@tanstack/react-query";
import { listChildChoices } from "../api/childChoicesCalls";

export const childChoicesKey = ["child-choices"] as const;

export function useChildChoices() {
    return useQuery({
        queryKey: childChoicesKey,
        queryFn: listChildChoices,
    });
}
