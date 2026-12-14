"use client";

import { useRef, type ChangeEvent } from "react";
import { addButton } from "./evidenceStyles";

type PhotoButtonProps = {
    disabled: boolean;
    onPick: (file: File) => void;
};

/** Opens the camera (or the gallery). The real file input stays hidden behind a real button. */
export function PhotoButton({ disabled, onPick }: Readonly<PhotoButtonProps>) {
    const input = useRef<HTMLInputElement>(null);

    const picked = (event: ChangeEvent<HTMLInputElement>) => {
        const file = event.target.files?.[0];
        // Clear it so picking the same photo again still counts as a change.
        event.target.value = "";
        if (file) onPick(file);
    };

    return (
        <>
            <button
                type="button"
                disabled={disabled}
                onClick={() => input.current?.click()}
                aria-describedby="photo-hint"
                className={addButton}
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
                    <path d="M4 8h3l2-3h6l2 3h3v11H4z" />
                    <circle cx="12" cy="13" r="3.5" />
                </svg>
                Add a photo
            </button>
            <input
                ref={input}
                type="file"
                accept="image/*"
                capture="environment"
                tabIndex={-1}
                aria-hidden="true"
                data-testid="photo-input"
                className="sr-only"
                onChange={picked}
            />
        </>
    );
}
