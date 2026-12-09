import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { getCurrentAdult } from "@/features/families/api/getCurrentAdult";
import { ParentWelcome } from "@/features/families/components/ParentWelcome";

export const metadata: Metadata = { title: "Your family" };
export const dynamic = "force-dynamic";

export default async function ParentPage() {
    const adult = await getCurrentAdult();
    // Layouts do not guard their pages (they render in parallel), so check here too.
    if (!adult) redirect("/signin");
    return <ParentWelcome displayName={adult.displayName} />;
}
