"use client";

import { useChildren } from "../hooks/useChildren";
import { ChildAvatar } from "./ChildAvatar";

export function ChildList() {
    const { data, isPending, isError, refetch } = useChildren();

    if (isPending) return <p className="text-muted">Loading your children…</p>;
    if (isError)
        return (
            <div className="flex flex-col items-start gap-2">
                <p role="alert" className="text-warning">
                    We could not load your children.
                </p>
                <button
                    type="button"
                    onClick={() => void refetch()}
                    className="min-h-11 rounded-full border border-input-border px-5 font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                >
                    Try again
                </button>
            </div>
        );
    if (data.length === 0)
        return (
            <p className="text-muted">
                No children yet. Add your first child here.
            </p>
        );

    return (
        <ul className="flex flex-wrap gap-4">
            {data.map((child) => (
                <li
                    key={child.id}
                    className="flex w-32 flex-col items-center gap-2.5 rounded-card-sm bg-background px-2 py-4"
                >
                    <ChildAvatar
                        name={child.displayName}
                        avatar={child.avatar}
                    />
                    <span className="max-w-full break-words text-center text-[15px] font-semibold">
                        {child.displayName}
                    </span>
                    <span className="text-xs text-muted">
                        Age {child.ageBand}
                    </span>
                </li>
            ))}
        </ul>
    );
}
