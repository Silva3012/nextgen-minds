"use client";

import { useRouter } from "next/navigation";
import { useEndChildSession } from "../hooks/useChildSession";

export function LogOutButton() {
    const router = useRouter();
    const end = useEndChildSession();

    function onClick() {
        end.mutate(undefined, {
            onSuccess: () => {
                router.replace("/login/child");
                router.refresh();
            },
        });
    }

    // Stays busy after success too, until the next page has loaded.
    const leaving = end.isPending || end.isSuccess;

    return (
        <span className="flex items-center gap-3">
            {end.isError ? (
                <span role="alert" className="text-sm text-warning">
                    Could not log out. Try again.
                </span>
            ) : null}
            <button
                type="button"
                onClick={onClick}
                disabled={leaving}
                className="h-11 rounded-full border border-input-border px-5 text-[15px] font-semibold hover:border-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:opacity-60"
            >
                {leaving ? "Logging out…" : "Log out"}
            </button>
        </span>
    );
}
