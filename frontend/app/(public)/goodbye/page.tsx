import type { Metadata } from "next";
import Link from "next/link";

export const metadata: Metadata = { title: "Goodbye" };

export default function GoodbyePage() {
    return (
        <section className="flex max-w-[480px] flex-col items-start gap-4 rounded-card bg-surface p-7">
            <h1 className="font-heading text-3xl leading-tight">
                Your family is deleted
            </h1>
            <p>
                Everything is gone: your account, your children, their projects
                and their photos and audio.
            </p>
            <p className="text-muted">
                You are signed out. You can sign up again any time.
            </p>
            <Link
                href="/"
                className="inline-flex h-[52px] items-center rounded-full bg-accent px-7 text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
            >
                Back to the start
            </Link>
        </section>
    );
}
