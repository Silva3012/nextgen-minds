import { ChildAvatar } from "@/features/families/components/ChildAvatar";
import { pillarTag } from "@/features/quests/questView";
import type { CheckWorkItem } from "../checkWorkView";
import { EvidenceThumbs } from "./EvidenceThumbs";

type CheckWorkCardProps = {
    item: CheckWorkItem;
    id: string;
    disabled: boolean;
    /** True while this card's confirm is on its way. */
    confirming?: boolean;
    onConfirm: () => void;
};

/** One finished mission: who did it, what they made, and a single Confirm. */
export function CheckWorkCard({
    item,
    id,
    disabled,
    confirming = false,
    onConfirm,
}: Readonly<CheckWorkCardProps>) {
    const tag = pillarTag(item.pillar);
    return (
        <article
            aria-labelledby={id}
            className="flex flex-col gap-4 rounded-card bg-surface p-7"
        >
            <div className="flex items-center gap-3.5">
                <ChildAvatar
                    name={item.childName}
                    avatar={item.avatar}
                    size="md"
                />
                <div className="flex min-w-0 flex-col gap-0.5">
                    <p className="text-sm text-muted">
                        {item.childName} · {item.questTitle}
                    </p>
                    <h2
                        id={id}
                        className="font-heading text-[24px] leading-tight"
                    >
                        {item.missionTitle}
                    </h2>
                </div>
            </div>
            <p>
                <span
                    className={`rounded-full px-3 py-1 text-[13px] font-bold ${tag.className}`}
                >
                    {tag.label}
                </span>
            </p>
            <EvidenceThumbs item={item} />
            {item.reflection ? (
                <p className="rounded-card-sm bg-background p-4 text-[15px] whitespace-pre-wrap">
                    <span className="block text-sm text-muted">
                        What {item.childName} wrote
                    </span>
                    {item.reflection}
                </p>
            ) : null}
            <div>
                <button
                    type="button"
                    disabled={disabled}
                    onClick={onConfirm}
                    className="inline-flex h-[52px] items-center justify-center rounded-full bg-accent px-8 text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
                >
                    {confirming ? "Confirming…" : "Confirm"}
                </button>
            </div>
        </article>
    );
}
