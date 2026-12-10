import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { getCurrentAdult } from "@/features/families/api/getCurrentAdult";
import { PillarsIntro } from "@/features/families/components/PillarsIntro";
import { SignUpForm } from "@/features/families/components/SignUpForm";

export const metadata: Metadata = { title: "Create your family account" };

export const dynamic = "force-dynamic";

export default async function SignUpPage() {
    if (await getCurrentAdult()) redirect("/parent");

    return (
        <div className="flex flex-wrap items-start gap-12 pt-6">
            <PillarsIntro />
            <SignUpForm />
        </div>
    );
}
