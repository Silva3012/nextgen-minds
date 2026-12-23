"use client";

import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";
import { PrimaryButton } from "@/components/PrimaryButton";
import { TextField } from "@/components/TextField";
import { FormMessage } from "@/features/families/components/FormMessage";
import { useSignIn } from "@/features/families/hooks/useAuthMutations";
import { signInMessages } from "@/features/families/problems";

type GrownUpsGateProps = { kidMode?: boolean };

/** Shown in the parent area while a child is logged in or kid mode is on. Signing in again unlocks it. */
export function GrownUpsGate({ kidMode = false }: GrownUpsGateProps) {
    const router = useRouter();
    const signIn = useSignIn();
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");

    const failure =
        signIn.data && !signIn.data.ok ? signIn.data.error : undefined;

    // Stays busy after success too, until the parent area has loaded.
    const busy = signIn.isPending || signIn.data?.ok === true;

    function onSubmit(event: FormEvent) {
        event.preventDefault();
        signIn.mutate(
            { email, password },
            {
                onSuccess: (result) => {
                    if (result.ok) router.refresh();
                },
            },
        );
    }

    return (
        <form
            onSubmit={onSubmit}
            className="flex w-full min-w-0 max-w-[480px] flex-col gap-4 rounded-card bg-surface p-7"
        >
            <h1 className="font-heading text-2xl">Grown-ups only</h1>
            <p className="text-muted">
                {kidMode
                    ? "Kid mode is on. Enter your password to open the parent area."
                    : "A child is logged in on this device. Enter your password to open the parent area."}
            </p>
            <TextField
                id="gate-email"
                label="Email"
                type="email"
                value={email}
                onChange={setEmail}
                autoComplete="email"
            />
            <TextField
                id="gate-password"
                label="Password"
                type="password"
                value={password}
                onChange={setPassword}
                autoComplete="current-password"
            />
            {failure ? (
                <FormMessage>{signInMessages[failure]}</FormMessage>
            ) : null}
            {signIn.isError ? (
                <FormMessage>
                    We can&apos;t reach the app. Check your internet and try
                    again.
                </FormMessage>
            ) : null}
            <PrimaryButton disabled={busy}>
                {busy ? "Checking…" : "Open parent area"}
            </PrimaryButton>
        </form>
    );
}
