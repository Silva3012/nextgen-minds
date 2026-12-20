import {
    sessionsText,
    type Answer,
    type PendingApproval,
} from "../approvalView";
import { CardFacts } from "./CardFacts";
import { MissionDisclosure } from "./MissionDisclosure";

const primary =
    "inline-flex h-[52px] items-center justify-center rounded-full bg-accent px-8 text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60";
const secondary =
    "inline-flex h-[52px] items-center justify-center rounded-full border-2 border-input-border bg-transparent px-6 text-[15px] font-bold text-foreground hover:border-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60";

type ApprovalCardProps = {
    approval: PendingApproval;
    disabled: boolean;
    /** The answer being sent for this card, if any: its button says so while it is on its way. */
    answering?: Answer;
    onAnswer: (answer: Answer) => void;
};

/** Screen 6: one project a child sent, with the facts a parent needs and the two answers. */
export function ApprovalCard({
    approval,
    disabled,
    answering,
    onAnswer,
}: Readonly<ApprovalCardProps>) {
    return (
        <article
            aria-labelledby={`approval-${approval.questId}`}
            className="flex flex-col gap-[18px] rounded-card bg-surface p-7"
        >
            <div className="flex items-center gap-3.5">
                <span
                    aria-hidden="true"
                    className="flex size-12 shrink-0 items-center justify-center rounded-full bg-create text-lg font-bold text-on-accent"
                >
                    {approval.childName.trim().charAt(0).toUpperCase()}
                </span>
                <div className="flex min-w-0 flex-col gap-0.5">
                    <p className="text-sm text-muted">
                        {approval.childName} wants to start
                    </p>
                    <h2
                        id={`approval-${approval.questId}`}
                        className="font-heading text-[26px] leading-tight"
                    >
                        {approval.title}
                    </h2>
                </div>
            </div>
            <p className="text-sm text-muted">{sessionsText(approval)}</p>
            <CardFacts approval={approval} />
            <MissionDisclosure missions={approval.missions} />
            <div className="flex flex-wrap items-center gap-3">
                <button
                    type="button"
                    disabled={disabled}
                    onClick={() => onAnswer("approve")}
                    className={primary}
                >
                    {answering === "approve" ? "Approving…" : "Approve"}
                </button>
                <button
                    type="button"
                    disabled={disabled}
                    onClick={() => onAnswer("reject")}
                    className={secondary}
                >
                    {answering === "reject" ? "Asking…" : "Ask for a new idea"}
                </button>
            </div>
        </article>
    );
}
