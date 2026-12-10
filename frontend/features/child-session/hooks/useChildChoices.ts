"use client";

import { useQuery } from "@tanstack/react-query";
import { listChildChoices } from "../api/childChoicesCalls";

export function useChildChoices() {
    return useQuery({
        queryKey: ["child-choices"],
        queryFn: listChildChoices,
    });
}
