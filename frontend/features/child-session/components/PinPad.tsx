"use client";

import { useEffect, useRef } from "react";

type PinPadProps = {
    onDigit: (digit: string) => void;
    onDelete: () => void;
    /** Called when Enter is pressed and the PIN is complete. */
    onSubmit?: () => void;
    canSubmit?: boolean;
    disabled?: boolean;
};

const digitRows = [
    ["1", "2", "3"],
    ["4", "5", "6"],
    ["7", "8", "9"],
];

const keyClass =
    "flex h-14 min-w-11 items-center justify-center rounded-full bg-surface text-[22px] font-semibold text-foreground hover:bg-border focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:opacity-60";

/** A 3×4 PIN pad. Physical keyboard digits and Backspace work too. */
export function PinPad({
    onDigit,
    onDelete,
    onSubmit,
    canSubmit,
    disabled,
}: PinPadProps) {
    // Keep the latest handlers in a ref so the listener is added only once.
    const latest = useRef({ onDigit, onDelete, onSubmit, canSubmit });
    useEffect(() => {
        latest.current = { onDigit, onDelete, onSubmit, canSubmit };
    });

    useEffect(() => {
        if (disabled) return;
        function onKeyDown(event: KeyboardEvent) {
            if (event.ctrlKey || event.metaKey || event.altKey) return;
            const target = event.target;
            if (
                target instanceof HTMLInputElement ||
                target instanceof HTMLTextAreaElement
            )
                return;
            const handlers = latest.current;
            if (/^\d$/.test(event.key)) handlers.onDigit(event.key);
            else if (event.key === "Backspace") handlers.onDelete();
            else if (
                event.key === "Enter" &&
                handlers.canSubmit &&
                !keepsOwnEnter(event.target)
            ) {
                // Stop a focused button (e.g. an avatar) from also activating.
                event.preventDefault();
                handlers.onSubmit?.();
            }
        }
        window.addEventListener("keydown", onKeyDown);
        return () => window.removeEventListener("keydown", onKeyDown);
    }, [disabled]);
    return (
        <div className="grid w-full max-w-[300px] grid-cols-3 gap-3">
            {digitRows.flat().map((digit) => (
                <button
                    key={digit}
                    type="button"
                    disabled={disabled}
                    onClick={() => onDigit(digit)}
                    className={keyClass}
                >
                    {digit}
                </button>
            ))}
            <span aria-hidden="true" />
            <button
                type="button"
                disabled={disabled}
                onClick={() => onDigit("0")}
                className={keyClass}
            >
                0
            </button>
            <button
                type="button"
                aria-label="Delete digit"
                data-pin-delete
                disabled={disabled}
                onClick={onDelete}
                className="flex h-14 min-w-11 items-center justify-center rounded-full text-muted hover:bg-surface focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:opacity-60"
            >
                <svg
                    width="24"
                    height="24"
                    viewBox="0 0 24 24"
                    fill="none"
                    stroke="currentColor"
                    strokeWidth="2"
                    strokeLinejoin="round"
                    aria-hidden="true"
                >
                    <path d="M9 5h11v14H9l-6-7z" />
                    <path d="M12 9l5 6M17 9l-5 6" />
                </svg>
            </button>
        </div>
    );
}

/** Links and the Delete key keep their own Enter behaviour; anything else submits a complete PIN. */
function keepsOwnEnter(target: EventTarget | null): boolean {
    return (
        target instanceof Element &&
        target.closest("a, [data-pin-delete]") !== null
    );
}
