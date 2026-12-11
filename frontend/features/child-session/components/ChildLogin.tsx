"use client";

import Link from "next/link";
import { useState } from "react";
import { useChildChoices } from "../hooks/useChildChoices";
import { ChildPicker } from "./ChildPicker";
import { PinForm } from "./PinForm";

const buttonClass =
    "inline-flex min-h-11 items-center justify-center rounded-full border border-input-border px-5 font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent";

export function ChildLogin() {
    const { data, isPending, isError, refetch } = useChildChoices();
    const [chosenId, setChosenId] = useState<string>();

    if (isPending)
        return (
            <p role="status" className="text-muted">
                Getting ready…
            </p>
        );
    if (isError)
        return (
            <div className="flex flex-col items-center gap-3">
                <p role="alert" className="text-warning">
                    We could not load the builders.
                </p>
                <button
                    type="button"
                    onClick={() => void refetch()}
                    className={buttonClass}
                >
                    Try again
                </button>
            </div>
        );
    if (data.length === 0)
        return (
            <div className="flex flex-col items-center gap-3 text-center">
                <p className="text-lg">No builders here yet.</p>
                <p className="text-muted">
                    A grown-up can add you in the Parent area.
                </p>
                <Link href="/parent" className={buttonClass}>
                    Go to Parent area
                </Link>
            </div>
        );

    const selected = data.find(
        (c) => c.childId === (chosenId ?? data[0]?.childId),
    );
    return (
        <>
            <ChildPicker
                kids={data}
                selectedId={selected?.childId}
                onSelect={setChosenId}
            />
            {selected ? (
                <PinForm
                    key={selected.childId}
                    childId={selected.childId}
                    displayName={selected.displayName}
                />
            ) : null}
        </>
    );
}
