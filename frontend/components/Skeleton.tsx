type SkeletonProps = { className?: string };

/**
 * A placeholder shape for content that is still loading. It pulses gently, and stays still when the
 * user prefers less motion. Hidden from screen readers: wrap skeletons in `LoadingRegion`, which says what is loading.
 */
export function Skeleton({ className = "" }: SkeletonProps) {
    return (
        <div
            aria-hidden="true"
            className={`rounded-input bg-border motion-safe:animate-pulse ${className}`}
        />
    );
}
