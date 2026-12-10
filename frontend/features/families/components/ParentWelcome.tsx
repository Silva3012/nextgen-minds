import Link from "next/link";
import { AddChildForm } from "./AddChildForm";
import { ChildList } from "./ChildList";

type ParentWelcomeProps = { displayName: string };

export function ParentWelcome({ displayName }: ParentWelcomeProps) {
    return (
        <div className="flex flex-col gap-8">
            <h1 className="font-heading text-4xl leading-tight">
                Welcome, {displayName}
            </h1>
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
                        <Link
                            href="/login/child"
                            className="inline-flex min-h-11 items-center rounded-full bg-accent px-5 font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                        >
                            Let a child log in
                        </Link>
                    </div>
                    <ChildList />
                </section>
                <section className="min-w-0 flex-[1_1_340px] rounded-card bg-surface p-7">
                    <AddChildForm />
                </section>
            </div>
        </div>
    );
}
