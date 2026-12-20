import { LoadingRegion } from "@/components/LoadingRegion";
import { Skeleton } from "@/components/Skeleton";

/** The interest tiles' grid while the interests load. */
export function InterestsSkeleton() {
    return (
        <LoadingRegion
            label="Getting interests"
            className="grid min-w-0 grid-cols-[repeat(auto-fill,minmax(150px,1fr))] gap-3"
        >
            {[1, 2, 3, 4, 5, 6, 7, 8].map((n) => (
                <Skeleton key={n} className="h-22 rounded-[18px]" />
            ))}
        </LoadingRegion>
    );
}
