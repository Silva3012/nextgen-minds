type ParentWelcomeProps = { displayName: string };

export function ParentWelcome({ displayName }: ParentWelcomeProps) {
    return (
        <div className="flex flex-col gap-8">
            <h1 className="font-heading text-4xl leading-tight">
                Welcome, {displayName}
            </h1>
            <section className="flex max-w-[640px] flex-col items-start gap-3 rounded-card bg-surface p-7">
                <h2 className="font-heading text-2xl">Add your first child</h2>
                <p className="text-muted">
                    Your family is ready. Adding a child comes next.
                </p>
                <button
                    type="button"
                    disabled
                    className="h-[52px] rounded-full bg-accent px-7 text-base font-bold text-on-accent disabled:cursor-not-allowed disabled:opacity-60"
                >
                    Add a child (coming soon)
                </button>
            </section>
        </div>
    );
}
