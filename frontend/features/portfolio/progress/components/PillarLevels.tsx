import { pillarDotClass, type PillarProgress } from "../progressView";

/** Screen 3: "My four pillars". Each tile names the pillar and says the level in words. */
export function PillarLevels({
    pillars,
    heading = "My four pillars",
}: Readonly<{ pillars: readonly PillarProgress[]; heading?: string }>) {
    return (
        <section
            aria-labelledby="pillars-heading"
            className="flex min-w-0 flex-col gap-3"
        >
            <h2
                id="pillars-heading"
                className="text-[13px] font-semibold tracking-[0.06em] text-muted uppercase"
            >
                {heading}
            </h2>
            <ul className="grid grid-cols-2 gap-3">
                {pillars.map((p) => (
                    <li
                        key={p.pillar}
                        className="flex flex-col gap-1.5 rounded-card-sm bg-surface p-4"
                    >
                        <span
                            aria-hidden="true"
                            className={`size-2.5 rounded-full ${pillarDotClass(p.pillar)}`}
                        />
                        <span className="text-base font-bold">{p.pillar}</span>
                        <span className="text-[13px] text-muted">
                            {p.level}
                        </span>
                    </li>
                ))}
            </ul>
        </section>
    );
}
