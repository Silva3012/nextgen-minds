"use client";

import { useChildProgress } from "../hooks/useChildProgress";
import { levelsLine } from "../progressView";

/** A compact "Create Spark · Discover Practise · …" line. An empty, still space while loading; nothing on failure. */
export function ChildLevelsLine({ childId }: Readonly<{ childId: string }>) {
    const { data, isPending } = useChildProgress(childId);
    // Keep the line's height so the tile does not jump, but show nothing: one small pulsing bar per child,
    // straight after the tiles' own skeleton, read as flicker.
    if (isPending) return <div aria-hidden="true" className="h-8" />;
    if (!data) return null;
    return (
        <p className="text-center text-xs leading-snug text-muted">
            {levelsLine(data.pillars)}
        </p>
    );
}
