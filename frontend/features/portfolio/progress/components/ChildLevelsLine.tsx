"use client";

import { Skeleton } from "@/components/Skeleton";
import { useChildProgress } from "../hooks/useChildProgress";
import { levelsLine } from "../progressView";

/** A compact "Create Spark · Discover Practise · …" line. A placeholder bar while loading; nothing on failure. */
export function ChildLevelsLine({ childId }: Readonly<{ childId: string }>) {
    const { data, isPending } = useChildProgress(childId);
    // Same height as the line, so the tile does not jump when it arrives.
    if (isPending) return <Skeleton className="h-8 w-32" />;
    if (!data) return null;
    return (
        <p className="text-center text-xs leading-snug text-muted">
            {levelsLine(data.pillars)}
        </p>
    );
}
