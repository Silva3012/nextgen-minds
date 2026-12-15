import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { getAdultState } from "@/features/families/api/getCurrentAdult";
import { CheckWorkView } from "@/features/portfolio/check-work/components/CheckWorkView";

export const metadata: Metadata = { title: "Check work" };
export const dynamic = "force-dynamic";

export default async function CheckWorkPage() {
    const state = await getAdultState();
    // Layouts do not guard their pages, so check here too.
    if (state.status === "signed-out") redirect("/signin");
    // A child session or kid mode locks the area: the layout shows the grown-ups gate instead.
    if (state.status !== "adult") return null;
    return <CheckWorkView />;
}
