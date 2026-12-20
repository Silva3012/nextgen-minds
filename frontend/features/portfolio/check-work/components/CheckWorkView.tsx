"use client";

import { useRouter } from "next/navigation";
import { useEffect, useState } from "react";
import { CardListSkeleton } from "@/components/CardListSkeleton";
import {
    itemKey,
    noteForConfirm,
    toCheckText,
    type CheckWorkItem,
} from "../checkWorkView";
import { useCheckWork, useConfirmMission } from "../hooks/useCheckWork";
import { CheckWorkCard } from "./CheckWorkCard";

/** The parent's list of finished missions to look at and confirm. */
export function CheckWorkView() {
    const router = useRouter();
    const query = useCheckWork();
    const confirm = useConfirmMission();
    const [note, setNote] = useState("");
    const outcome = query.data;

    // A lock or sign-out found mid-visit: reload the layout, which shows the gate or sign-in.
    const kicked = outcome?.kind === "locked" || outcome?.kind === "signed_out";
    useEffect(() => {
        if (kicked) router.refresh();
    }, [kicked, router]);

    function onConfirm(item: CheckWorkItem) {
        confirm.mutate(
            { assignmentId: item.assignmentId, missionKey: item.missionKey },
            {
                onSuccess: (result) => {
                    setNote(
                        noteForConfirm(
                            result,
                            item.childName,
                            item.missionTitle,
                        ) ?? "",
                    );
                    // Reload the layout so the nav count changes (or the gate / sign-in shows).
                    if (result.kind !== "unknown") router.refresh();
                },
                onError: () =>
                    setNote("Something went wrong. Please try again."),
            },
        );
    }

    const items = outcome?.kind === "list" ? outcome.items : [];

    return (
        <div className="flex flex-col gap-6">
            <h1 className="font-heading text-4xl leading-tight">
                Check work{" "}
                {items.length > 0 ? (
                    <span className="ml-1 rounded-full bg-accent px-3 py-1 align-middle font-sans text-sm font-bold text-on-accent">
                        {toCheckText(items.length)}
                    </span>
                ) : null}
            </h1>
            <p className="max-w-[640px] text-muted">
                Look at the photos or voice notes. If the work is real, confirm
                it. Confirmed missions help your child level up.
            </p>
            <p role="status" className="min-h-6 text-base font-semibold">
                {note}
            </p>
            <Body
                pending={query.isPending}
                failed={query.isError}
                items={items}
                busy={confirm.isPending}
                confirming={confirm.isPending ? confirm.variables : undefined}
                onRetry={() => void query.refetch()}
                onConfirm={onConfirm}
            />
        </div>
    );
}

type BodyProps = {
    pending: boolean;
    failed: boolean;
    items: CheckWorkItem[];
    busy: boolean;
    confirming: { assignmentId: string; missionKey: string } | undefined;
    onRetry: () => void;
    onConfirm: (item: CheckWorkItem) => void;
};

function Body({
    pending,
    failed,
    items,
    busy,
    confirming,
    onRetry,
    onConfirm,
}: BodyProps) {
    if (pending) return <CardListSkeleton label="Getting the work to check" />;
    if (failed)
        return (
            <section className="flex max-w-[560px] flex-col items-start gap-3 rounded-card bg-surface p-7">
                <p>We can&apos;t load the work to check right now.</p>
                <button
                    type="button"
                    onClick={onRetry}
                    className="inline-flex h-11 items-center rounded-full border-2 border-input-border px-6 font-bold hover:border-accent"
                >
                    Try again
                </button>
            </section>
        );
    if (items.length === 0)
        return (
            <p className="max-w-[560px] rounded-card bg-surface p-7 text-lg">
                Nothing to check right now.
            </p>
        );
    return (
        <div className="flex max-w-[860px] flex-col gap-6">
            {items.map((item) => (
                <CheckWorkCard
                    key={itemKey(item)}
                    id={`check-${itemKey(item)}`}
                    item={item}
                    disabled={busy}
                    confirming={
                        confirming?.assignmentId === item.assignmentId &&
                        confirming.missionKey === item.missionKey
                    }
                    onConfirm={() => onConfirm(item)}
                />
            ))}
        </div>
    );
}
