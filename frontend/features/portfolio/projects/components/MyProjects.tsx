import Link from "next/link";
import { BadgeRow } from "../../progress/components/BadgeRow";
import { PillarLevels } from "../../progress/components/PillarLevels";
import type { PortfolioView } from "../projectsView";
import { PdfDownloadLink } from "./PdfDownloadLink";
import { ProjectCard } from "./ProjectCard";

/** Screen 8: header with export, skill levels and badges on the side, project cards in the main column. */
export function MyProjects({ view }: Readonly<{ view: PortfolioView }>) {
    return (
        <div className="flex flex-col gap-7">
            <div className="flex flex-wrap items-center justify-between gap-4">
                <h1 className="font-heading text-[40px] leading-[1.1]">
                    My projects
                </h1>
                <PdfDownloadLink href="/api/me/portfolio.pdf">
                    Export portfolio (PDF)
                </PdfDownloadLink>
            </div>
            <div className="flex flex-wrap items-start gap-6">
                <aside className="flex min-w-0 flex-[1_1_300px] flex-col gap-5">
                    <PillarLevels
                        pillars={view.pillars}
                        heading="My skill trees"
                    />
                    <BadgeRow badges={view.badges} heading="Badges" />
                </aside>
                <section
                    aria-label="Projects"
                    className="min-w-0 flex-[2_1_520px]"
                >
                    {view.projects.length === 0 ? (
                        <p className="text-lg text-muted">
                            No projects yet.{" "}
                            <Link href="/" className="font-semibold">
                                Start one from Home.
                            </Link>
                        </p>
                    ) : (
                        <ul className="grid grid-cols-[repeat(auto-fill,minmax(260px,1fr))] gap-4">
                            {view.projects.map((project) => (
                                <ProjectCard
                                    key={project.assignmentId}
                                    project={project}
                                />
                            ))}
                        </ul>
                    )}
                </section>
            </div>
        </div>
    );
}
