import Link from "next/link";
import { ChildAvatar } from "@/features/families/components/ChildAvatar";
import type { ChildChoice } from "../api/childChoicesCalls";

type ChildPickerProps = {
    kids: readonly ChildChoice[];
    selectedId: string | undefined;
    onSelect: (id: string) => void;
};

export function ChildPicker({ kids, selectedId, onSelect }: ChildPickerProps) {
    return (
        <ul className="flex flex-wrap justify-center gap-4">
            {kids.map((child) => {
                const selected = child.childId === selectedId;
                return (
                    <li key={child.childId}>
                        <button
                            type="button"
                            aria-pressed={selected}
                            onClick={() => onSelect(child.childId)}
                            className={`flex w-32 flex-col items-center gap-2.5 rounded-[20px] border-2 bg-surface px-2 py-4 text-[15px] font-semibold text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent ${selected ? "border-accent" : "border-transparent hover:border-input-border"}`}
                        >
                            <ChildAvatar
                                name={child.displayName}
                                avatar={child.avatar}
                            />
                            <span className="max-w-full break-words">
                                {child.displayName}
                            </span>
                        </button>
                    </li>
                );
            })}
            <li>
                <Link
                    href="/parent"
                    className="flex h-full min-h-11 w-32 flex-col items-center gap-2.5 rounded-[20px] border-2 border-dashed border-input-border px-2 py-4 text-[15px] font-semibold text-muted hover:text-muted"
                >
                    <span
                        aria-hidden="true"
                        className="flex size-16 items-center justify-center rounded-full border-2 border-input-border text-2xl"
                    >
                        +
                    </span>
                    Add child
                </Link>
            </li>
        </ul>
    );
}
