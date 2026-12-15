"use client";

import { useState } from "react";
import { finishedText, ratedText, type RatableProject } from "../ratingsView";
import { RatingForm } from "./RatingForm";

type RatingItemProps = {
    project: RatableProject;
    onStale: () => void;
    onLocked: () => void;
};

/** One finished project: the form when unrated (or being changed), else a compact line. */
export function RatingItem({
    project,
    onStale,
    onLocked,
}: Readonly<RatingItemProps>) {
    const [changing, setChanging] = useState(false);

    if (project.stars !== null && !changing)
        return (
            <li className="flex flex-wrap items-center justify-between gap-3 rounded-card-sm bg-background px-5 py-3">
                <p>{ratedText(project.questTitle, project.stars)}</p>
                <button
                    type="button"
                    onClick={() => setChanging(true)}
                    aria-label={`Change rating for ${project.questTitle}`}
                    className="min-h-11 rounded-full border border-input-border px-5 font-semibold hover:border-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                >
                    Change
                </button>
            </li>
        );

    return (
        <li className="flex flex-col gap-3 rounded-card-sm bg-background p-5">
            <div>
                <p className="text-sm text-muted">
                    {project.childName} · {finishedText(project.finishedAt)}
                </p>
                <h3 className="font-heading text-xl">{project.questTitle}</h3>
            </div>
            <RatingForm
                project={project}
                onDone={() => setChanging(false)}
                onStale={onStale}
                onLocked={onLocked}
            />
        </li>
    );
}
