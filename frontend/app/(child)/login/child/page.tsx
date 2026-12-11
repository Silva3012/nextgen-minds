import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { getAdultState } from "@/features/families/api/getCurrentAdult";
import { ChildLogin } from "@/features/child-session/components/ChildLogin";

export const metadata: Metadata = { title: "Who's building today?" };
export const dynamic = "force-dynamic";

export default async function ChildLoginPage() {
    const state = await getAdultState();
    if (state.status === "signed-out") redirect("/signin");
    if (state.status === "child-session") redirect("/");
    // `kid-mode` is the normal case here: the picker works while the parent area is locked.

    return (
        <>
            <h1 className="text-center font-heading text-4xl">
                Who&apos;s building today?
            </h1>
            <ChildLogin />
        </>
    );
}
