import Link from "next/link";
import {
    coverAlt,
    projectHref,
    statusLine,
    type PortfolioProject,
} from "../projectsView";
import { PillarMarks } from "./PillarMarks";

/** One project: photo of the work (or a plain placeholder), title, status, pillar marks, stamp. */
export function ProjectCard({
    project,
}: Readonly<{ project: PortfolioProject }>) {
    const href = projectHref(project);
    return (
        <li className="relative flex flex-col overflow-hidden rounded-card bg-surface">
            {project.cover ? (
                // eslint-disable-next-line @next/next/no-img-element -- short-lived SAS URL; no image optimisation
                <img
                    src={project.cover.url}
                    alt={coverAlt(project.questTitle)}
                    className="h-40 w-full object-cover"
                />
            ) : (
                <div
                    aria-hidden="true"
                    className="flex h-40 items-center justify-center bg-border text-[13px] text-muted"
                >
                    Your photo of the work
                </div>
            )}
            <div className="flex flex-col gap-2 p-4">
                <h3 className="text-[17px] font-bold">
                    {href ? (
                        <Link
                            href={href}
                            className="text-foreground after:absolute after:inset-0 hover:text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                        >
                            {project.questTitle}
                        </Link>
                    ) : (
                        project.questTitle
                    )}
                </h3>
                <p className="text-sm text-muted">{statusLine(project)}</p>
                <PillarMarks pillars={project.pillarsWithEvidence} />
                {project.hasStamp ? (
                    <span className="self-start rounded-full bg-accent px-2.5 py-1 text-xs font-bold text-on-accent">
                        Quest stamp
                    </span>
                ) : null}
            </div>
        </li>
    );
}
