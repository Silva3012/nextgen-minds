import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { getCurrentAdult } from "@/features/families/api/getCurrentAdult";
import { SignInForm } from "@/features/families/components/SignInForm";

export const metadata: Metadata = { title: "Sign in" };

export const dynamic = "force-dynamic";

export default async function SignInPage() {
    if (await getCurrentAdult()) redirect("/parent");

    return (
        <div className="flex justify-center pt-6">
            <SignInForm />
        </div>
    );
}
