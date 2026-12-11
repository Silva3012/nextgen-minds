"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect } from "react";
import { useQuestRequestStatus } from "../hooks/useQuestRequestStatus";
import { MakingProgress } from "./MakingProgress";

type RequestStatusProps = { requestId: string };

const linkButton =
    "inline-flex h-[52px] items-center justify-center rounded-full bg-accent px-7 text-base font-bold text-on-accent hover:text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent";

export function RequestStatus({ requestId }: RequestStatusProps) {
    const router = useRouter();
    const { view, query } = useQuestRequestStatus(requestId);
    const questId =
        query.data?.kind === "found" ? query.data.request.questId : null;

    useEffect(() => {
        if (view.kind === "signed_out") router.replace("/login/child");
        if (view.kind === "ready" && questId)
            router.replace(`/projects/${questId}`);
    }, [view.kind, questId, router]);

    if (query.isError && !query.data)
        return (
            <Card title="We can't check right now">
                <p className="text-muted">
                    Something went wrong. Please try again.
                </p>
                <button
                    type="button"
                    onClick={() => void query.refetch()}
                    className={linkButton}
                >
                    Try again
                </button>
            </Card>
        );

    switch (view.kind) {
        case "loading":
        case "making":
            return (
                <Card title="Making your project…">
                    <p className="text-muted">
                        This only takes a moment. Stay on this page.
                    </p>
                    <MakingProgress />
                </Card>
            );
        case "ready":
            return (
                <Card title="Your project is ready!">
                    <p className="text-muted">Great news. It is all made.</p>
                    <Link
                        href={questId ? `/projects/${questId}` : "/"}
                        className={linkButton}
                    >
                        {questId ? "See my project" : "Back home"}
                    </Link>
                </Card>
            );
        case "failed":
            return (
                <Card title="That did not work">
                    <p className="text-muted">{view.message}</p>
                    <Link href="/projects/new" className={linkButton}>
                        Try again
                    </Link>
                </Card>
            );
        case "not_found":
            return (
                <Card title="We can't find that project">
                    <p className="text-muted">
                        Maybe the link is old. Let&apos;s start a new one.
                    </p>
                    <Link href="/projects/new" className={linkButton}>
                        New project
                    </Link>
                </Card>
            );
        case "signed_out":
            return (
                <Card title="Let's log you in again">
                    <p className="text-muted">One moment…</p>
                </Card>
            );
    }
}

function Card({
    title,
    children,
}: Readonly<{ title: string; children: React.ReactNode }>) {
    return (
        <section
            aria-live="polite"
            className="flex max-w-[560px] flex-col items-start gap-4 rounded-card bg-surface p-7"
        >
            <h1 className="font-heading text-3xl leading-tight">{title}</h1>
            {children}
        </section>
    );
}
