import type { Metadata } from "next";
import { PillarsIntro } from "@/features/families/components/PillarsIntro";
import { SignUpForm } from "@/features/families/components/SignUpForm";

export const metadata: Metadata = { title: "Create your family account" };

export default function SignUpPage() {
    return (
        <div className="flex flex-wrap items-start gap-12 pt-6">
            <PillarsIntro />
            <SignUpForm />
        </div>
    );
}
