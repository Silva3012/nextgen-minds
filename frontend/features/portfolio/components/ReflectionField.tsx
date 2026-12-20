"use client";

import { useState } from "react";
import { useSaveReflection } from "../hooks/useSaveReflection";
import {
    maxReflectionLength,
    reflectionFallback,
    reflectionMessage,
} from "../evidenceView";
import { primarySmallButton } from "./evidenceStyles";

type ReflectionFieldProps = {
    assignmentId: string;
    missionKey: string;
    /** The saved text from the server, if any. */
    saved: string | null | undefined;
};

/**
 * "What surprised you?" with an explicit Save button. A saved-as-you-type field would
 * check half-written words and show errors while a child is still typing; Save checks once,
 * when they say they are done.
 */
export function ReflectionField({
    assignmentId,
    missionKey,
    saved,
}: Readonly<ReflectionFieldProps>) {
    const save = useSaveReflection(assignmentId, missionKey);
    const [draft, setDraft] = useState<string | null>(null);
    const value = draft ?? saved ?? "";
    const dirty = draft !== null && draft !== (saved ?? "");

    const rejected =
        save.data?.kind === "rejected"
            ? reflectionMessage(save.data.code)
            : save.isError
              ? reflectionFallback
              : undefined;
    const justSaved = save.data?.kind === "saved" && !dirty;

    return (
        <div className="flex flex-col gap-1.5">
            <label htmlFor="reflect" className="text-sm font-semibold">
                What surprised you?
            </label>
            <textarea
                id="reflect"
                rows={3}
                maxLength={maxReflectionLength}
                value={value}
                placeholder="Type your answer"
                aria-invalid={rejected ? true : undefined}
                aria-describedby="reflect-note"
                onChange={(e) => {
                    setDraft(e.target.value);
                    save.reset();
                }}
                className="resize-y rounded-input border border-input-border bg-background px-3.5 py-3 text-[15px] text-foreground placeholder:text-muted"
            />
            <div className="flex flex-wrap items-center gap-3">
                <button
                    type="button"
                    disabled={!dirty || save.isPending}
                    onClick={() => save.mutate(value)}
                    className={primarySmallButton}
                >
                    {save.isPending ? "Saving…" : "Save"}
                </button>
                <span id="reflect-note" className="text-sm text-muted">
                    {value.length} / {maxReflectionLength}
                </span>
            </div>
            <p
                role="status"
                className={`min-h-5 text-sm ${rejected ? "text-warning" : "text-muted"}`}
            >
                {rejected ?? (justSaved ? "Saved." : "")}
            </p>
        </div>
    );
}
