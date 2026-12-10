"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";
import { PrimaryButton } from "@/components/PrimaryButton";
import { TextField } from "@/components/TextField";
import { signInMessages } from "../problems";
import { useSignIn } from "../hooks/useAuthMutations";
import { FormMessage } from "./FormMessage";

export function SignInForm() {
    const router = useRouter();
    const signIn = useSignIn();
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");

    const failure =
        signIn.data && !signIn.data.ok ? signIn.data.error : undefined;

    function onSubmit(event: FormEvent) {
        event.preventDefault();
        signIn.mutate(
            { email, password },
            {
                onSuccess: (result) => {
                    if (result.ok) router.push("/parent");
                },
            },
        );
    }

    return (
        <form
            onSubmit={onSubmit}
            className="flex w-full min-w-0 max-w-[480px] flex-col gap-4 rounded-card bg-surface p-7"
        >
            <h1 className="font-heading text-2xl">Parent sign in</h1>
            <TextField
                id="email"
                label="Email"
                type="email"
                value={email}
                onChange={setEmail}
                placeholder="you@example.com"
                autoComplete="email"
            />
            <TextField
                id="password"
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
            <PrimaryButton disabled={signIn.isPending}>
                {signIn.isPending ? "Signing in…" : "Sign in"}
            </PrimaryButton>
            <p className="text-sm text-muted">
                New here?{" "}
                <Link
                    href="/signup"
                    className="inline-block py-3.5 -my-3.5 underline"
                >
                    Create a family account
                </Link>
            </p>
        </form>
    );
}
