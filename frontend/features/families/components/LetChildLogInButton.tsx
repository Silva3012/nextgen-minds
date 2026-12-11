"use client";

import { useRouter } from "next/navigation";
import { useTurnOnKidMode } from "../hooks/useAuthMutations";

/** Locks the parent area (kid mode), then opens the child picker. */
export function LetChildLogInButton() {
    const router = useRouter();
    const kidMode = useTurnOnKidMode();

    function onClick() {
        kidMode.mutate(undefined, {
            onSuccess: () => {
                // Replace, so Back cannot return to the parent page.
                router.replace("/login/child");
                router.refresh();
            },
        });
    }

    return (
        <span className="flex flex-wrap items-center gap-3">
            {kidMode.isError ? (
                <span role="alert" className="text-sm text-warning">
                    Could not start. Try again.
                </span>
            ) : null}
            <button
                type="button"
                onClick={onClick}
                disabled={kidMode.isPending}
                className="inline-flex min-h-11 items-center rounded-full bg-accent px-5 font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:opacity-60"
            >
                Let a child log in
            </button>
        </span>
    );
}
