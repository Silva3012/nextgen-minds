"use client";

import type { Interest } from "../interests";

type InterestPickerProps = {
    options: readonly Interest[];
    selected: readonly string[];
    onToggle: (key: string) => void;
};

/** Toggle buttons. Pressed ones get a yellow border and a tick (not colour alone). */
export function InterestPicker({
    options,
    selected,
    onToggle,
}: InterestPickerProps) {
    return (
        <div
            role="group"
            aria-label="Interests"
            className="grid min-w-0 grid-cols-[repeat(auto-fill,minmax(150px,1fr))] gap-3"
        >
            {options.map(({ key, label }) => {
                const pressed = selected.includes(key);
                return (
                    <button
                        key={key}
                        type="button"
                        aria-pressed={pressed}
                        onClick={() => onToggle(key)}
                        className={`flex h-22 items-center justify-between rounded-[18px] border-2 px-[18px] text-left text-[17px] focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent ${pressed ? "border-accent bg-selected font-bold" : "border-transparent bg-surface font-semibold hover:border-input-border"}`}
                    >
                        {label}
                        {pressed ? (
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
                                className="text-accent"
                            >
                                <path d="M5 12l5 5 9-10" />
                            </svg>
                        ) : null}
                    </button>
                );
            })}
        </div>
    );
}
