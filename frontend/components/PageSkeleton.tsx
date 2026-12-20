import { LoadingRegion } from "./LoadingRegion";
import { Skeleton } from "./Skeleton";

/** A page heading and one card. The fallback for routes without a skeleton of their own. */
export function PageSkeleton({ label = "Loading" }: { label?: string }) {
    return (
        <LoadingRegion label={label} className="flex flex-col gap-8">
            <div className="flex flex-col gap-3">
                <Skeleton className="h-10 w-64 max-w-full" />
                <Skeleton className="h-5 w-80 max-w-full" />
            </div>
            <div className="flex max-w-[720px] flex-col gap-4 rounded-card bg-surface p-7">
                <Skeleton className="h-6 w-48" />
                <Skeleton className="h-4 w-full" />
                <Skeleton className="h-4 w-3/4" />
            </div>
        </LoadingRegion>
    );
}
