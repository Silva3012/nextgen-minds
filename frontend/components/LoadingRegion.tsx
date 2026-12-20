type LoadingRegionProps = {
    /** What screen readers hear, e.g. "Getting your projects". */
    label: string;
    className?: string;
    children: React.ReactNode;
};

/** Wraps skeleton shapes: one polite status message for screen readers, the shapes for everyone else. */
export function LoadingRegion({
    label,
    className = "",
    children,
}: LoadingRegionProps) {
    return (
        <div role="status" className={className}>
            <span className="sr-only">{label}</span>
            {children}
        </div>
    );
}
