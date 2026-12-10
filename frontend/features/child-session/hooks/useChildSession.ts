"use client";

import { useMutation } from "@tanstack/react-query";
import { endChildSession, startChildSession } from "../api/childSessionCalls";

export function useStartChildSession() {
    return useMutation({ mutationFn: startChildSession });
}

export function useEndChildSession() {
    return useMutation({ mutationFn: endChildSession });
}
