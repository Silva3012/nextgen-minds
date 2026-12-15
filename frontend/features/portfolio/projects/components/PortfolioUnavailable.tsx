import Link from "next/link";

/** Shown when the portfolio could not be loaded. */
export function PortfolioUnavailable() {
    return (
        <section className="flex flex-col items-start gap-3 rounded-card bg-surface p-7">
            <h1 className="font-heading text-2xl">My projects</h1>
            <p role="alert" className="text-warning">
                We could not load your projects. Please try again.
            </p>
            <Link
                href="/portfolio"
                className="inline-flex min-h-11 items-center rounded-full border border-input-border px-5 font-semibold"
            >
                Try again
            </Link>
        </section>
    );
}
