"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState, type FormEvent } from "react";
import { PrimaryButton } from "@/components/PrimaryButton";
import { TextField } from "@/components/TextField";
import { useSignUp } from "../hooks/useAuthMutations";
import { FormMessage } from "./FormMessage";

export function SignUpForm() {
    const router = useRouter();
    const signUp = useSignUp();
    const [name, setName] = useState("");
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [consent, setConsent] = useState(false);

    const outcome = signUp.data;
    const errors = outcome && !outcome.ok ? outcome.errors : undefined;

    // Stays busy after success too, until the parent area has loaded.
    const busy = signUp.isPending || outcome?.ok === true;

    function onSubmit(event: FormEvent) {
        event.preventDefault();
        signUp.mutate(
            { name, email, password, consent },
            {
                onSuccess: (result) => {
                    if (!result.ok) return;
                    router.push("/parent");
                    // Drops pages the router fetched while signed out (see SignInForm).
                    router.refresh();
                },
            },
        );
    }

    return (
        <form
            onSubmit={onSubmit}
            noValidate
            className="flex min-w-0 max-w-[480px] flex-[1_1_380px] flex-col gap-4 rounded-card bg-surface p-7"
        >
            <h2 className="font-heading text-2xl">
                Create your family account
            </h2>
            <TextField
                id="name"
                label="Your name"
                type="text"
                value={name}
                onChange={setName}
                placeholder="e.g. Nomsa Dlamini"
                autoComplete="name"
                error={errors?.fields.name}
            />
            <TextField
                id="email"
                label="Email"
                type="email"
                value={email}
                onChange={setEmail}
                placeholder="you@example.com"
                autoComplete="email"
                error={
                    errors?.fields.email ? (
                        <>
                            {errors.fields.email}
                            {errors.emailTaken ? (
                                <>
                                    {" "}
                                    <Link
                                        href="/signin"
                                        className="inline-block py-3.5 -my-3.5 underline"
                                    >
                                        Sign in instead
                                    </Link>
                                </>
                            ) : null}
                        </>
                    ) : undefined
                }
            />
            <TextField
                id="password"
                label="Password"
                type="password"
                value={password}
                onChange={setPassword}
                placeholder="At least 10 characters"
                autoComplete="new-password"
                error={errors?.fields.password}
            />
            <div className="flex flex-col gap-1.5">
                <label
                    htmlFor="consent"
                    className="flex min-h-11 cursor-pointer items-center gap-3"
                >
                    <input
                        id="consent"
                        name="consent"
                        type="checkbox"
                        checked={consent}
                        onChange={(e) => setConsent(e.target.checked)}
                        aria-invalid={errors?.fields.consent ? true : undefined}
                        aria-describedby={
                            errors?.fields.consent ? "consent-error" : undefined
                        }
                        className="size-[22px] shrink-0 accent-accent"
                    />
                    <span className="py-0.5 text-[13px] leading-[1.45] text-muted">
                        I am this child&apos;s parent or guardian, and I consent
                        to NextGen Minds processing their information as set out
                        in the{" "}
                        <Link
                            href="/privacy"
                            className="inline-block py-3.5 -my-3.5 underline"
                        >
                            privacy notice
                        </Link>
                        .
                    </span>
                </label>
                {errors?.fields.consent ? (
                    <p id="consent-error" className="text-sm text-warning">
                        {errors.fields.consent}
                    </p>
                ) : null}
            </div>
            <p className="text-[13px] text-muted">
                We keep photos of the work, never of your child.
            </p>
            {errors?.form ? <FormMessage>{errors.form}</FormMessage> : null}
            {signUp.isError ? (
                <FormMessage>
                    We can&apos;t reach the app. Check your internet and try
                    again.
                </FormMessage>
            ) : null}
            <PrimaryButton disabled={busy}>
                {busy ? "Creating…" : "Create account"}
            </PrimaryButton>
        </form>
    );
}
