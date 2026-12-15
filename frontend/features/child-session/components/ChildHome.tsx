import Link from "next/link";
import { CurrentProjectCard } from "@/features/missions/components/CurrentProjectCard";
import type { AssignmentView } from "@/features/missions/missionView";
import { ChildProgressCards } from "@/features/portfolio/progress/components/ChildProgressCards";
import type { ProgressView } from "@/features/portfolio/progress/progressView";

type ChildHomeProps = {
    displayName: string;
    /** The project in progress, if there is one. */
    current?: AssignmentView | null;
    /** Levels and badges; left out when they could not be loaded. */
    progress?: ProgressView | null;
};

/** The child's Home: greeting, the current project and the way into a new one. */
export function ChildHome({ displayName, current, progress }: ChildHomeProps) {
    return (
        <div className="flex flex-col gap-8">
            <div className="flex flex-wrap items-center justify-between gap-4">
                <div className="flex flex-col gap-1.5">
                    <h1 className="font-heading text-[40px] leading-[1.1]">
                        Hi {displayName}
                    </h1>
                    <p className="text-[17px] text-muted">
                        Ready to build something today?
                    </p>
                </div>
                <Link
                    href="/projects/new"
                    className={
                        current
                            ? "inline-flex h-[52px] items-center justify-center rounded-full border-2 border-accent px-6 text-[15px] font-bold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                            : "inline-flex h-[52px] items-center justify-center rounded-full bg-accent px-7 text-base font-bold text-on-accent hover:bg-accent-hover hover:text-on-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                    }
                >
                    {current ? "Start a new project" : "New project"}
                </Link>
            </div>
            {current ? (
                <CurrentProjectCard view={current} />
            ) : (
                <section className="rounded-card bg-surface p-7">
                    <p className="text-lg">
                        Got an idea? Let&apos;s make a project.
                    </p>
                </section>
            )}
            <ChildProgressCards progress={progress} />
        </div>
    );
}
