import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { ApprovalsView } from "@/features/approvals/components/ApprovalsView";
import { getAdultState } from "@/features/families/api/getCurrentAdult";

export const metadata: Metadata = { title: "Approvals" };
export const dynamic = "force-dynamic";

export default async function ApprovalsPage() {
    const state = await getAdultState();
    // Layouts do not guard their pages, so check here too.
    if (state.status === "signed-out") redirect("/signin");
    // A child session or kid mode locks the area: the layout shows the grown-ups gate instead.
    if (state.status !== "adult") return null;
    return <ApprovalsView />;
}
