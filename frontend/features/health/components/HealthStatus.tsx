import type { HealthView } from "../healthView";

type HealthStatusProps = { view: HealthView };

type RowProps = { label: string; value: string };

function Row({ label, value }: RowProps) {
    return (
        <div className="flex flex-col gap-1">
            <dt className="text-xs font-semibold tracking-[0.06em] text-muted uppercase">
                {label}
            </dt>
            <dd className="text-lg font-semibold">{value}</dd>
        </div>
    );
}

export function HealthStatus({ view }: HealthStatusProps) {
    if (view.kind === "unreachable") {
        return (
            <section className="flex flex-col gap-3 rounded-card bg-surface p-7">
                <h2 className="font-heading text-2xl">
                    We can&apos;t reach the app
                </h2>
                <div role="status">
                    <span className="rounded-full bg-warning px-3 py-1 text-xs font-bold text-on-accent">
                        Not reachable
                    </span>
                </div>
                <p className="text-muted">
                    The server is not answering. Check that it is running, then
                    reload.
                </p>
            </section>
        );
    }

    const healthy = view.kind === "healthy";
    return (
        <section className="flex flex-col gap-4 rounded-card bg-surface p-7">
            <div className="flex flex-wrap items-center justify-between gap-2">
                <h2 className="font-heading text-2xl">
                    {healthy ? "All good" : "Something is wrong"}
                </h2>
                <span
                    role="status"
                    className={`rounded-full px-3 py-1 text-xs font-bold text-on-accent ${healthy ? "bg-build" : "bg-warning"}`}
                >
                    {healthy ? "Healthy" : "Unhealthy"}
                </span>
            </div>
            <dl className="grid grid-cols-1 gap-4 sm:grid-cols-3">
                <Row label="App" value={healthy ? "Healthy" : "Unhealthy"} />
                <Row label="Database" value={view.database} />
                <Row label="Version" value={view.version} />
            </dl>
        </section>
    );
}
