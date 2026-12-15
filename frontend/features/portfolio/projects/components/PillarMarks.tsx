import { pillarDotClass } from "../../progress/progressView";
import { pillarMarks } from "../projectsView";
import type { PortfolioProject } from "../projectsView";

/** Five marks: a coloured dot, the pillar name and a tick or dash. Not colour only. */
export function PillarMarks({
    pillars,
}: Readonly<{ pillars: PortfolioProject["pillarsWithEvidence"] }>) {
    return (
        <ul
            aria-label="Pillars with evidence"
            className="flex flex-wrap gap-x-3 gap-y-1"
        >
            {pillarMarks(pillars).map((mark) => (
                <li
                    key={mark.pillar}
                    aria-label={mark.label}
                    className={`flex items-center gap-1 text-xs ${mark.done ? "font-semibold text-foreground" : "text-muted"}`}
                >
                    <span
                        aria-hidden="true"
                        className={`size-2.5 rounded-full ${mark.done ? pillarDotClass(mark.pillar) : "bg-border"}`}
                    />
                    <span aria-hidden="true">
                        {mark.pillar} {mark.done ? "✓" : "—"}
                    </span>
                </li>
            ))}
        </ul>
    );
}
