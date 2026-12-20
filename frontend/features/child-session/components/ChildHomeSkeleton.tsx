import { LoadingRegion } from "@/components/LoadingRegion";
import { Skeleton } from "@/components/Skeleton";

/** The child's Home while the current project and progress load. The greeting shows straight away. */
export function ChildHomeSkeleton({
    displayName,
}: Readonly<{ displayName: string }>) {
    return (
        <div className="flex flex-col gap-8">
            <div className="flex flex-wrap items-center justify-between gap-4">
                <div className="flex flex-col gap-1.5">
                    <h1 className="font-heading text-[40px] leading-[1.1]">
                        Hi {displayName}
                    </h1>
                    <p className="text-[17px] text-muted">
                        Ready to build something today?
                    </p>
                </div>
                <Skeleton className="h-[52px] w-44 rounded-full" />
            </div>
            <LoadingRegion
                label="Getting your projects"
                className="flex flex-col gap-8"
            >
                <div className="flex flex-col gap-4 rounded-card bg-surface p-7">
                    <Skeleton className="h-4 w-32" />
                    <Skeleton className="h-8 w-72 max-w-full" />
                    <Skeleton className="h-2.5 w-full" />
                    <Skeleton className="h-[52px] w-full rounded-full sm:w-48" />
                </div>
                <div className="flex flex-wrap items-start gap-6">
                    <div className="grid min-w-0 flex-[1_1_300px] grid-cols-2 gap-3">
                        {[1, 2, 3, 4].map((n) => (
                            <Skeleton
                                key={n}
                                className="h-20 rounded-card-sm"
                            />
                        ))}
                    </div>
                    <Skeleton className="h-40 min-w-0 flex-[1_1_300px] rounded-card" />
                </div>
            </LoadingRegion>
        </div>
    );
}
