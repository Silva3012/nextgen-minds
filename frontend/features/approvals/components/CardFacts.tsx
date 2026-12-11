import {
    helpText,
    materialsCostText,
    type PendingApproval,
} from "../approvalView";

const tick = (
    <svg
        width="20"
        height="20"
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="2.6"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
        className="shrink-0 text-build"
    >
        <path d="M5 12l5 5 9-10" />
    </svg>
);

const warn = (
    <svg
        width="20"
        height="20"
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="2.2"
        strokeLinejoin="round"
        aria-hidden="true"
        className="shrink-0 text-warning"
    >
        <path d="M12 3l10 18H2z" />
        <path d="M12 10v5M12 18v.5" />
    </svg>
);

/** The checks the system guarantees, then what the parent helps with. AI text is shown as text. */
export function CardFacts({
    approval,
}: Readonly<{ approval: PendingApproval }>) {
    const help = helpText(approval.adultSteps);
    return (
        <ul className="grid gap-3 text-[15px] [grid-template-columns:repeat(auto-fill,minmax(240px,1fr))]">
            <Fact icon={tick} text="All four pillars, plus a Show" />
            <Fact
                icon={tick}
                text={materialsCostText(approval.estimatedTotalCostZar)}
            />
            <Fact icon={tick} text="Safety check passed" />
            {help ? <Fact icon={warn} text={help} /> : null}
            {/* Notes come from the AI and may repeat; the list never reorders, so the index keeps keys unique. */}
            {approval.safetyNotes.map((note, index) => (
                <Fact key={`${index}-${note}`} icon={warn} text={note} />
            ))}
        </ul>
    );
}

function Fact({
    icon,
    text,
}: Readonly<{ icon: React.ReactNode; text: string }>) {
    return (
        <li className="flex items-center gap-2.5">
            {icon}
            {text}
        </li>
    );
}
