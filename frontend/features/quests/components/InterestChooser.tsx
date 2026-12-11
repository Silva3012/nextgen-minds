"use client";

import { useState } from "react";
import {
    joinLabels,
    pickVisible,
    surpriseMe,
    type Interest,
} from "../interests";
import { InterestPicker } from "./InterestPicker";

type InterestChooserProps = {
    all: readonly Interest[];
    selected: readonly string[];
    onToggle: (key: string) => void;
    /** Replaces the picks; `message` is announced to the child. */
    onReplace: (keys: readonly string[], message: string) => void;
};

const moreButton =
    "min-h-11 rounded-full border-2 border-input-border px-5 text-base font-semibold hover:border-accent focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent";

/**
 * The eight chips plus "Show me others" and "Surprise me".
 *
 * The random draw lives in a lazy `useState` initialiser. This component only mounts after the
 * list has loaded in the browser, so the server never renders it and nothing can mismatch.
 */
export function InterestChooser({
    all,
    selected,
    onToggle,
    onReplace,
}: InterestChooserProps) {
    const [visibleKeys, setVisibleKeys] = useState(() =>
        pickVisible(all, [], [], Math.random),
    );
    const options = visibleKeys
        .map((key) => all.find((i) => i.key === key))
        .filter((i): i is Interest => i !== undefined);

    function showOthers() {
        setVisibleKeys(pickVisible(all, selected, visibleKeys, Math.random));
    }

    function surprise() {
        const keys = surpriseMe(all, Math.random);
        setVisibleKeys(pickVisible(all, keys, visibleKeys, Math.random));
        onReplace(keys, `We picked ${joinLabels(all, keys)} for you!`);
    }

    return (
        <div className="flex flex-col gap-4">
            <InterestPicker
                options={options}
                selected={selected}
                onToggle={onToggle}
            />
            <div className="flex flex-wrap gap-3">
                <button
                    type="button"
                    onClick={showOthers}
                    className={moreButton}
                >
                    Show me others
                </button>
                <button type="button" onClick={surprise} className={moreButton}>
                    Surprise me
                </button>
            </div>
        </div>
    );
}
