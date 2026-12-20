import { Skeleton } from "@/components/Skeleton";

type FormCardSkeletonProps = { fields: number; className?: string };

/** A form card's shape (heading, labelled fields, a button). Wrap it in a `LoadingRegion`. */
export function FormCardSkeleton({
    fields,
    className = "",
}: FormCardSkeletonProps) {
    return (
        <div
            className={`flex w-full min-w-0 max-w-[480px] flex-col gap-4 rounded-card bg-surface p-7 ${className}`}
        >
            <Skeleton className="h-7 w-48" />
            {Array.from({ length: fields }, (_, i) => `field-${i}`).map(
                (key) => (
                    <div key={key} className="flex flex-col gap-2">
                        <Skeleton className="h-4 w-24" />
                        <Skeleton className="h-12 w-full" />
                    </div>
                ),
            )}
            <Skeleton className="h-[52px] w-40 rounded-full" />
        </div>
    );
}
