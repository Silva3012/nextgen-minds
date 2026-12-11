"use client";

import { useMutation } from "@tanstack/react-query";
import { createQuestRequest } from "../api/questRequestCalls";

export function useCreateQuestRequest() {
    return useMutation({ mutationFn: createQuestRequest });
}
