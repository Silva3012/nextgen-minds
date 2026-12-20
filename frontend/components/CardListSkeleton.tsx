import { LoadingRegion } from "./LoadingRegion";
import { Skeleton } from "./Skeleton";

type CardListSkeletonProps = { label: string };

/** Two parent cards (avatar, title, details, a button) while a list of them loads. Used by Approvals and Check work. */
export function CardListSkeleton({ label }: CardListSkeletonProps) {
    return (
        <LoadingRegion
            label={label}
            className="flex max-w-[860px] flex-col gap-6"
        >
            {[1, 2].map((n) => (
                <div
                    key={n}
                    className="flex flex-col gap-4 rounded-card bg-surface p-7"
                >
                    <div className="flex items-center gap-3.5">
                        <Skeleton className="size-11 shrink-0 rounded-full" />
                        <div className="flex flex-1 flex-col gap-2">
                            <Skeleton className="h-4 w-40" />
                            <Skeleton className="h-7 w-2/3" />
                        </div>
                    </div>
                    <Skeleton className="h-4 w-full" />
                    <Skeleton className="h-4 w-1/2" />
                    <Skeleton className="h-[52px] w-40 rounded-full" />
                </div>
            ))}
        </LoadingRegion>
    );
}
