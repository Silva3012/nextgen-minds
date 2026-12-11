"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { signIn, signOut, signUp, turnOnKidMode } from "../api/authCalls";

export function useSignUp() {
    return useMutation({ mutationFn: signUp });
}

export function useSignIn() {
    return useMutation({ mutationFn: signIn });
}

// Signing out and turning on kid mode both lock the adult area. Drop every
// cached query so Back cannot show the previous adult's data.
export function useSignOut() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: signOut,
        onSuccess: () => queryClient.clear(),
    });
}

export function useTurnOnKidMode() {
    const queryClient = useQueryClient();
    return useMutation({
        mutationFn: turnOnKidMode,
        onSuccess: () => queryClient.clear(),
    });
}
