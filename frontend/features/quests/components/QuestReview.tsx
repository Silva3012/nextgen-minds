"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useEffect } from "react";
import { useQuest } from "../hooks/useQuest";
import { headerText } from "../questView";
import { MissionList } from "./MissionList";
import { QuestActions } from "./QuestActions";
import { QuestReviewSkeleton } from "./QuestReviewSkeleton";
import { QuestSidePanel } from "./QuestSidePanel";

const linkButton =
    "inline-flex h-[52px] items-center justify-center rounded-full bg-accent px-7 text-base font-bold text-on-accent hover:text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent";

/** Screen 5: read the project idea, then send it to a parent or ask for a new one. */
export function QuestReview({ questId }: Readonly<{ questId: string }>) {
    const router = useRouter();
    const query = useQuest(questId);
    const outcome = query.data;
    const signedOut = outcome?.kind === "signed_out";

    useEffect(() => {
        if (signedOut) router.replace("/login/child");
    }, [signedOut, router]);

    if (signedOut) return <Message title="Let's log you in again" />;
    if (query.isPending) return <QuestReviewSkeleton />;
    if (query.isError && !outcome)
        return (
            <Message title="We can't open it right now">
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
            </Message>
        );
    if (!outcome || outcome.kind !== "found")
        return (
            <Message title="We can't find that project">
                <p className="text-muted">
                    Maybe the link is old. Let&apos;s start a new one.
                </p>
                <Link href="/projects/new" className={linkButton}>
                    New project
                </Link>
            </Message>
        );

    const { quest } = outcome;
    return (
        <div className="flex flex-wrap items-start gap-8">
            <section className="flex min-w-0 flex-[2_1_560px] flex-col gap-5">
                <div className="flex flex-col gap-2">
                    <p className="text-[13px] font-semibold tracking-[0.06em] text-muted uppercase">
                        {headerText(quest)}
                    </p>
                    <h1 className="font-heading text-4xl leading-[1.1] md:text-[40px]">
                        {quest.title}
                    </h1>
                    <p className="text-lg leading-snug text-foreground/90">
                        {quest.drivingQuestion}
                    </p>
                </div>
                <MissionList missions={quest.missions} />
            </section>
            <QuestSidePanel view={quest}>
                <QuestActions questId={quest.id} status={quest.status} />
            </QuestSidePanel>
        </div>
    );
}

function Message({
    title,
    children,
}: Readonly<{ title: string; children?: React.ReactNode }>) {
    return (
        <section
            role="status"
            className="flex max-w-[560px] flex-col items-start gap-4 rounded-card bg-surface p-7"
        >
            <h1 className="font-heading text-3xl leading-tight">{title}</h1>
            {children}
        </section>
    );
}
