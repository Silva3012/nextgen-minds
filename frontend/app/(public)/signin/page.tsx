import type { Metadata } from "next";
import { SignInForm } from "@/features/families/components/SignInForm";

export const metadata: Metadata = { title: "Sign in" };

export default function SignInPage() {
    return (
        <div className="flex justify-center pt-6">
            <SignInForm />
        </div>
    );
}
