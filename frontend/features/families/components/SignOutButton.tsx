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

    // Stays busy after success too, until the next page has loaded.
    const leaving = signOut.isPending || signOut.isSuccess;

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
                disabled={leaving}
                className="h-11 rounded-full border border-input-border px-5 text-[15px] font-semibold hover:border-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:opacity-60"
            >
                {leaving ? "Signing out…" : "Sign out"}
            </button>
        </span>
    );
}
