import { LoadingRegion } from "@/components/LoadingRegion";
import { Skeleton } from "@/components/Skeleton";

/** Screen 5's shape while the project idea loads: title, driving question, missions, side panel. */
export function QuestReviewSkeleton() {
    return (
        <LoadingRegion
            label="Getting your project"
            className="flex flex-wrap items-start gap-8"
        >
            <div className="flex min-w-0 flex-[2_1_560px] flex-col gap-5">
                <div className="flex flex-col gap-3">
                    <Skeleton className="h-4 w-40" />
                    <Skeleton className="h-10 w-3/4" />
                    <Skeleton className="h-5 w-full" />
                </div>
                {[1, 2, 3, 4, 5].map((n) => (
                    <Skeleton key={n} className="h-20 rounded-card-sm" />
                ))}
            </div>
            <div className="flex min-w-0 flex-[1_1_320px] flex-col gap-[18px] rounded-card bg-surface p-6">
                <Skeleton className="h-5 w-32" />
                <Skeleton className="h-4 w-full" />
                <Skeleton className="h-4 w-2/3" />
                <Skeleton className="h-[52px] w-full rounded-full" />
                <Skeleton className="h-[52px] w-full rounded-full" />
            </div>
        </LoadingRegion>
    );
}
