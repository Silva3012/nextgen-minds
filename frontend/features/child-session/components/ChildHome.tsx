import Link from "next/link";

type ChildHomeProps = { displayName: string };

/** The child's Home shell: greeting and the way into a new project. */
export function ChildHome({ displayName }: ChildHomeProps) {
    return (
        <div className="flex flex-col gap-8">
            <div className="flex flex-col gap-1.5">
                <h1 className="font-heading text-[40px] leading-[1.1]">
                    Hi {displayName}
                </h1>
                <p className="text-[17px] text-muted">
                    Ready to build something today?
                </p>
            </div>
            <section className="rounded-card bg-surface p-7">
                <p className="text-lg">
                    Got an idea? Let&apos;s make a project.
                </p>
                <Link
                    href="/projects/new"
                    className="mt-4 inline-flex h-[52px] items-center justify-center rounded-full bg-accent px-7 text-base font-bold text-on-accent hover:bg-accent-hover hover:text-on-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                >
                    New project
                </Link>
            </section>
        </div>
    );
}
