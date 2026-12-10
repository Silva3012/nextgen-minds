import type { Metadata } from "next";
import { CONSENT_VERSION } from "@/features/families/consentVersion";

export const metadata: Metadata = { title: "Privacy notice" };

export default function PrivacyPage() {
    return (
        <article className="flex max-w-[640px] flex-col gap-4">
            <h1 className="font-heading text-4xl leading-tight">
                Privacy notice
            </h1>
            <p className="text-muted">
                The full privacy notice is coming soon. This page is a
                placeholder until it is ready.
            </p>
            <p>
                Version: <strong>{CONSENT_VERSION}</strong>
            </p>
            <h2 className="font-heading text-2xl">What we keep</h2>
            <ul className="list-disc pl-6 text-muted">
                <li>We do not keep an email address for your child.</li>
                <li>We do not keep photos of your child.</li>
                <li>We keep photos and audio of the work your child makes.</li>
            </ul>
        </article>
    );
}
