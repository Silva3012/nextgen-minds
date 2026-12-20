import { LoadingRegion } from "@/components/LoadingRegion";
import { Skeleton } from "@/components/Skeleton";
import { FormCardSkeleton } from "./FormCardSkeleton";

/** The parent home's shape while it loads: welcome, the children card and the add-child form. */
export function ParentHomeSkeleton() {
    return (
        <LoadingRegion
            label="Loading your family"
            className="flex flex-col gap-8"
        >
            <Skeleton className="h-10 w-72 max-w-full" />
            <div className="flex flex-wrap items-start gap-6">
                <div className="flex min-w-0 flex-[2_1_380px] flex-col gap-4 rounded-card bg-surface p-7">
                    <div className="flex flex-wrap items-center justify-between gap-3">
                        <Skeleton className="h-7 w-36" />
                        <Skeleton className="h-11 w-40 rounded-full" />
                    </div>
                    <div className="flex flex-wrap gap-4">
                        {[1, 2].map((n) => (
                            <Skeleton
                                key={n}
                                className="h-52 w-44 rounded-card-sm"
                            />
                        ))}
                    </div>
                </div>
                <FormCardSkeleton
                    fields={2}
                    className="max-w-none flex-[1_1_340px]"
                />
            </div>
        </LoadingRegion>
    );
}
