import { LoadingRegion } from "@/components/LoadingRegion";
import { Skeleton } from "@/components/Skeleton";

/** Screen 7's shape while the mission loads: header and progress, the steps, and the side panel. */
export function MissionPlayerSkeleton() {
    return (
        <LoadingRegion
            label="Getting your mission"
            className="flex flex-col gap-8"
        >
            <div className="flex flex-wrap items-center gap-x-6 gap-y-3">
                <Skeleton className="h-4 w-48" />
                <Skeleton className="h-2.5 min-w-24 flex-1 rounded-full" />
            </div>
            <div className="flex flex-wrap items-start gap-8">
                <div className="flex min-w-0 flex-[3_1_520px] flex-col gap-5">
                    <Skeleton className="h-7 w-28 rounded-full" />
                    <Skeleton className="h-10 w-3/4" />
                    {[1, 2, 3, 4].map((n) => (
                        <Skeleton key={n} className="h-5 w-full" />
                    ))}
                </div>
                <div className="flex min-w-0 flex-[2_1_320px] flex-col gap-4 rounded-card bg-surface p-6">
                    <Skeleton className="h-6 w-48" />
                    <Skeleton className="h-4 w-full" />
                    <Skeleton className="h-[52px] w-full rounded-full" />
                </div>
            </div>
        </LoadingRegion>
    );
}
