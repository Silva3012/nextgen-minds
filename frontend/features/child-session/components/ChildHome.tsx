type ChildHomeProps = { displayName: string };

/** The child's Home shell: greeting only. Real content arrives in later slices. */
export function ChildHome({ displayName }: ChildHomeProps) {
    return (
        <div className="flex flex-col gap-8">
            <div className="flex flex-col gap-1.5">
                <h1 className="font-heading text-[40px] leading-[1.1]">
                    Hi {displayName}
                </h1>
                <p className="text-[17px] text-muted">
                    Ready to build something today?
                </p>
            </div>
            <section className="rounded-card bg-surface p-7">
                <p className="text-lg">Your first project is coming soon.</p>
            </section>
        </div>
    );
}
