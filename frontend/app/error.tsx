"use client";

type ErrorProps = { reset: () => void };

export default function ErrorPage({ reset }: ErrorProps) {
    return (
        <section className="mx-auto my-10 flex max-w-[1200px] flex-col items-start gap-3 rounded-card bg-surface p-7">
            <h1 className="font-heading text-2xl">Oops, something broke</h1>
            <p className="text-muted">Please try again.</p>
            <button
                type="button"
                onClick={reset}
                className="h-12 rounded-full bg-accent px-7 font-bold text-on-accent hover:bg-accent-hover"
            >
                Try again
            </button>
        </section>
    );
}
