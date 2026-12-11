/** Four dots in the pillar colours that fade gently in turn. Still when the child prefers less motion. */
export function MakingProgress() {
    const dots = [
        "bg-create",
        "bg-discover [animation-delay:200ms]",
        "bg-engineer [animation-delay:400ms]",
        "bg-build [animation-delay:600ms]",
    ];
    return (
        <div aria-hidden="true" className="flex gap-3 py-2">
            {dots.map((cls) => (
                <span
                    key={cls}
                    className={`size-4 rounded-full motion-safe:animate-pulse ${cls}`}
                />
            ))}
        </div>
    );
}
