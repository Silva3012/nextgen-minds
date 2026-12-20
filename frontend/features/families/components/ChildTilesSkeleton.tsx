import { LoadingRegion } from "@/components/LoadingRegion";
import { Skeleton } from "@/components/Skeleton";

/** The parent's child tiles while the list loads. */
export function ChildTilesSkeleton() {
    return (
        <LoadingRegion
            label="Loading your children"
            className="flex flex-wrap gap-4"
        >
            {[1, 2].map((n) => (
                <div
                    key={n}
                    className="flex w-44 flex-col items-center gap-2.5 rounded-card-sm bg-background px-2 py-4"
                >
                    <Skeleton className="size-16 rounded-full" />
                    <Skeleton className="h-4 w-20" />
                    <Skeleton className="h-3 w-12" />
                    <Skeleton className="h-11 w-24 rounded-full" />
                </div>
            ))}
        </LoadingRegion>
    );
}
