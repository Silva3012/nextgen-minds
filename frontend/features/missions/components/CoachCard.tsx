/** The "?" coach card under the steps. Text only: a question to think about, no input and no chat. */
export function CoachCard({ question }: Readonly<{ question: string }>) {
    return (
        <aside
            aria-label="Think about this"
            className="flex gap-3.5 rounded-card-sm bg-surface p-[18px]"
        >
            <span
                aria-hidden="true"
                className="flex size-9 shrink-0 items-center justify-center rounded-full bg-build font-bold text-on-accent"
            >
                ?
            </span>
            <p className="min-w-0 text-base leading-normal">{question}</p>
        </aside>
    );
}
