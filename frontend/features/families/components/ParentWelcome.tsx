import Link from "next/link";
import { reviewLinkText } from "@/features/approvals/approvalView";
import { RateProjects } from "@/features/quests/ratings/components/RateProjects";
import { AddChildForm } from "./AddChildForm";
import { LetChildLogInButton } from "./LetChildLogInButton";
import { ChildList } from "./ChildList";

type ParentWelcomeProps = { displayName: string; waiting: number };

export function ParentWelcome({ displayName, waiting }: ParentWelcomeProps) {
    const review = reviewLinkText(waiting);
    return (
        <div className="flex flex-col gap-8">
            <h1 className="font-heading text-4xl leading-tight">
                Welcome, {displayName}
            </h1>
            {review ? (
                <Link
                    href="/parent/approvals"
                    className="inline-flex min-h-11 items-center self-start rounded-full bg-accent px-6 text-base font-bold text-on-accent hover:bg-accent-hover hover:text-on-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                >
                    {review}
                </Link>
            ) : null}
            <div className="flex flex-wrap items-start gap-6">
                <section
                    aria-labelledby="children-heading"
                    className="flex min-w-0 flex-[2_1_380px] flex-col gap-4 rounded-card bg-surface p-7"
                >
                    <div className="flex flex-wrap items-center justify-between gap-3">
                        <h2
                            id="children-heading"
                            className="font-heading text-2xl"
                        >
                            My children
                        </h2>
                        <LetChildLogInButton />
                    </div>
                    <ChildList />
                </section>
                <section className="min-w-0 flex-[1_1_340px] rounded-card bg-surface p-7">
                    <AddChildForm />
                </section>
            </div>
            <RateProjects />
        </div>
    );
}
