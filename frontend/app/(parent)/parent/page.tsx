import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { getWaitingCount } from "@/features/approvals/api/getWaitingCount";
import { getAdultState } from "@/features/families/api/getCurrentAdult";
import { ParentWelcome } from "@/features/families/components/ParentWelcome";

export const metadata: Metadata = { title: "Your family" };
export const dynamic = "force-dynamic";

export default async function ParentPage() {
    const state = await getAdultState();
    // Layouts do not guard their pages (they render in parallel), so check here too.
    if (state.status === "signed-out") redirect("/signin");
    // A child session or kid mode locks the area: the layout shows the grown-ups gate instead.
    if (state.status !== "adult") return null;
    const waiting = await getWaitingCount();
    return (
        <ParentWelcome
            displayName={state.adult.displayName}
            waiting={waiting}
        />
    );
}
