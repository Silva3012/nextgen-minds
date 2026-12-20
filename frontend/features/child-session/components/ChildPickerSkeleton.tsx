import { LoadingRegion } from "@/components/LoadingRegion";
import { Skeleton } from "@/components/Skeleton";

/** The row of builder tiles on the child picker, while it loads. */
export function ChildPickerSkeleton() {
    return (
        <LoadingRegion
            label="Getting the builders"
            className="flex flex-wrap justify-center gap-4"
        >
            {[1, 2, 3].map((n) => (
                <div
                    key={n}
                    className="flex w-32 flex-col items-center gap-2.5 rounded-[20px] bg-surface px-2 py-4"
                >
                    <Skeleton className="size-16 rounded-full" />
                    <Skeleton className="h-4 w-16" />
                </div>
            ))}
        </LoadingRegion>
    );
}
