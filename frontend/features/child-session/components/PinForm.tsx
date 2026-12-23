"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { childLoginMessage } from "../childSession";
import { useStartChildSession } from "../hooks/useChildSession";
import { addDigit, deleteDigit, isPinComplete } from "../pinPad";
import { PinDots } from "./PinDots";
import { PinPad } from "./PinPad";

type PinFormProps = { childId: string; displayName: string };

/** PIN entry for one child. Remount (via `key`) to start over for another child. */
export function PinForm({ childId, displayName }: PinFormProps) {
    const router = useRouter();
    const start = useStartChildSession();
    const [pin, setPin] = useState("");
    const failure = start.data && !start.data.ok ? start.data.error : undefined;
    const complete = isPinComplete(pin);

    function onDigit(digit: string) {
        start.reset();
        setPin((current) => addDigit(current, digit));
    }

    // Stays busy after a right PIN too, until Home has loaded.
    const busy = start.isPending || start.data?.ok === true;

    function submit() {
        if (!complete || busy) return;
        start.mutate(
            { childId, pin },
            {
                onSuccess: (result) => {
                    if (result.ok) {
                        router.replace("/");
                        router.refresh();
                    } else setPin("");
                },
            },
        );
    }

    return (
        <form
            onSubmit={(event) => {
                event.preventDefault();
                submit();
            }}
            className="flex w-full flex-col items-center gap-7"
        >
            <p className="text-base text-muted">
                {displayName}, enter your secret PIN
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
                    We can&apos;t reach the app. Check your internet and try
                    again.
                </p>
            ) : null}
            <PinPad
                onDigit={onDigit}
                onDelete={() => setPin(deleteDigit)}
                onSubmit={submit}
                canSubmit={complete && !busy}
                disabled={busy}
            />
            <button
                type="submit"
                disabled={!complete || busy}
                className="h-[52px] w-full max-w-[300px] rounded-full bg-accent text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
            >
                {busy ? "Checking…" : "Let’s go"}
            </button>
        </form>
    );
}
