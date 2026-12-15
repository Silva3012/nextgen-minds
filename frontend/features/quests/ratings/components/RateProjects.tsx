"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { useRatings } from "../hooks/useRatings";
import { staleNote } from "../ratingsView";
import { RatingItem } from "./RatingItem";

/** "How did these projects go?" Hidden while loading and when there is nothing to rate. */
export function RateProjects() {
    const router = useRouter();
    const { data, isError, refetch } = useRatings();
    const [note, setNote] = useState("");

    if (isError)
        return (
            <section className="flex flex-wrap items-center gap-3 rounded-card bg-surface p-7">
                <p className="text-muted">
                    We couldn&apos;t load your finished projects to rate.
                </p>
                <button
                    type="button"
                    onClick={() => void refetch()}
                    className="inline-flex min-h-11 items-center rounded-full border-2 border-accent px-5 font-bold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                >
                    Try again
                </button>
            </section>
        );

    if (!data || data.length === 0) return null;

    return (
        <section
            aria-labelledby="rate-heading"
            className="flex flex-col gap-4 rounded-card bg-surface p-7"
        >
            <h2 id="rate-heading" className="font-heading text-2xl">
                How did these projects go?
            </h2>
            <p className="text-muted">
                Your stars help us pick better projects for other families.
            </p>
            <p role="status" className="min-h-6 text-sm text-warning">
                {note}
            </p>
            <ul className="flex flex-col gap-4">
                {data.map((project) => (
                    <RatingItem
                        key={project.questId}
                        project={project}
                        onStale={() => setNote(staleNote)}
                        onLocked={() => router.refresh()}
                    />
                ))}
            </ul>
        </section>
    );
}
