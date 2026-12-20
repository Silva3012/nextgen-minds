import { LoadingRegion } from "@/components/LoadingRegion";
import { Skeleton } from "@/components/Skeleton";

/** Screen 8's shape while the portfolio loads: header, skill trees and badges, project cards. */
export function MyProjectsSkeleton() {
    return (
        <LoadingRegion
            label="Getting your projects"
            className="flex flex-col gap-7"
        >
            <div className="flex flex-wrap items-center justify-between gap-4">
                <Skeleton className="h-10 w-56" />
                <Skeleton className="h-11 w-52 rounded-full" />
            </div>
            <div className="flex flex-wrap items-start gap-6">
                <div className="flex min-w-0 flex-[1_1_300px] flex-col gap-5">
                    <div className="grid grid-cols-2 gap-3">
                        {[1, 2, 3, 4].map((n) => (
                            <Skeleton
                                key={n}
                                className="h-20 rounded-card-sm"
                            />
                        ))}
                    </div>
                    <Skeleton className="h-32 rounded-card" />
                </div>
                <div className="grid min-w-0 flex-[2_1_520px] grid-cols-[repeat(auto-fill,minmax(260px,1fr))] gap-4">
                    {[1, 2, 3].map((n) => (
                        <Skeleton key={n} className="h-64 rounded-card" />
                    ))}
                </div>
            </div>
        </LoadingRegion>
    );
}
