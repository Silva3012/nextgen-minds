"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { useChildren } from "@/features/families/hooks/useChildren";
import { childLoginMessage } from "../childSession";
import { useStartChildSession } from "../hooks/useChildSession";
import { addDigit, deleteDigit, isPinComplete } from "../pinPad";
import { ChildPicker } from "./ChildPicker";
import { PinDots } from "./PinDots";
import { PinPad } from "./PinPad";

const buttonClass =
    "inline-flex min-h-11 items-center justify-center rounded-full border border-input-border px-5 font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent";

export function ChildLogin() {
    const router = useRouter();
    const { data, isPending, isError, refetch } = useChildren();
    const start = useStartChildSession();
    const [chosenId, setChosenId] = useState<string>();
    const [pin, setPin] = useState("");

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

    const selected = data.find((c) => c.id === (chosenId ?? data[0]?.id));
    const failure = start.data && !start.data.ok ? start.data.error : undefined;

    function onSelect(id: string) {
        setChosenId(id);
        setPin("");
        start.reset();
    }

    function onDigit(digit: string) {
        start.reset();
        setPin((current) => addDigit(current, digit));
    }

    function onDelete() {
        setPin(deleteDigit);
    }

    function submit() {
        if (!selected || !isPinComplete(pin) || start.isPending) return;
        start.mutate(
            { childId: selected.id, pin },
            {
                onSuccess: (result) => {
                    if (result.ok) {
                        router.push("/");
                        router.refresh();
                    } else setPin("");
                },
            },
        );
    }

    return (
        <>
            <ChildPicker
                kids={data}
                selectedId={selected?.id}
                onSelect={onSelect}
            />
            {selected ? (
                <form
                    onSubmit={(event) => {
                        event.preventDefault();
                        submit();
                    }}
                    className="flex w-full flex-col items-center gap-7"
                >
                    <p className="text-base text-muted">
                        {selected.displayName}, enter your secret PIN
                    </p>
                    <PinDots pin={pin} />
                    {failure ? (
                        <p
                            role="alert"
                            className="max-w-[300px] text-center text-warning"
                        >
                            {childLoginMessage(failure)}
                        </p>
                    ) : null}
                    {start.isError ? (
                        <p
                            role="alert"
                            className="max-w-[300px] text-center text-warning"
                        >
                            We can&apos;t reach the app. Check your internet and
                            try again.
                        </p>
                    ) : null}
                    <PinPad
                        onDigit={onDigit}
                        onDelete={onDelete}
                        disabled={start.isPending}
                    />
                    <button
                        type="submit"
                        disabled={!isPinComplete(pin) || start.isPending}
                        className="h-[52px] w-full max-w-[300px] rounded-full bg-accent text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
                    >
                        {start.isPending ? "Checking…" : "Let’s go"}
                    </button>
                </form>
            ) : null}
        </>
    );
}
