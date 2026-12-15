"use client";

import { useChildProgress } from "../hooks/useChildProgress";
import { levelsLine } from "../progressView";

/** A compact "Create Spark · Discover Practise · …" line. Renders nothing while loading or on failure. */
export function ChildLevelsLine({ childId }: Readonly<{ childId: string }>) {
    const { data } = useChildProgress(childId);
    if (!data) return null;
    return (
        <p className="text-center text-xs leading-snug text-muted">
            {levelsLine(data.pillars)}
        </p>
    );
}
