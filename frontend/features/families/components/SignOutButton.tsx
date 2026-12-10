"use client";

import { useRouter } from "next/navigation";
import { useSignOut } from "../hooks/useAuthMutations";

export function SignOutButton() {
    const router = useRouter();
    const signOut = useSignOut();

    function onClick() {
        signOut.mutate(undefined, {
            onSuccess: () => {
                router.replace("/signin");
                router.refresh();
            },
        });
    }

    return (
        <span className="flex items-center gap-3">
            {signOut.isError ? (
                <span role="alert" className="text-sm text-warning">
                    Could not sign out. Try again.
                </span>
            ) : null}
            <button
                type="button"
                onClick={onClick}
                disabled={signOut.isPending}
                className="h-11 rounded-full border border-input-border px-5 text-[15px] font-semibold hover:border-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:opacity-60"
            >
                Sign out
            </button>
        </span>
    );
}
