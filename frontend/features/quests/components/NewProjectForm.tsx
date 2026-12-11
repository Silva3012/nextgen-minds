"use client";

import { useState } from "react";
import { TextField } from "@/components/TextField";
import { FormMessage } from "@/features/families/components/FormMessage";
import { useInterests } from "../hooks/useInterests";
import { useNewProjectFlow } from "../hooks/useNewProjectFlow";
import {
    DEFAULT_MINUTES,
    DEFAULT_SESSIONS,
    NOTICED_MAX_LENGTH,
    canGenerate,
    limitMessage,
    toggleInterest,
} from "../interests";
import { genericMessage } from "../requestProblems";
import { InterestChooser } from "./InterestChooser";
import { LibraryOfferCard } from "./LibraryOfferCard";
import { TimeChoice } from "./TimeChoice";

export function NewProjectForm() {
    const flow = useNewProjectFlow();
    const [selected, setSelected] = useState<readonly string[]>([]);
    const [notice, setNotice] = useState("");
    const interests = useInterests();
    const [noticed, setNoticed] = useState("");
    const [sessions, setSessions] = useState(DEFAULT_SESSIONS);
    const [minutes, setMinutes] = useState(DEFAULT_MINUTES);

    function onToggle(key: string) {
        const result = toggleInterest(selected, key);
        setSelected(result.selected);
        setNotice(result.blocked ? limitMessage : "");
    }

    function onReplace(keys: readonly string[], message: string) {
        setSelected(keys);
        setNotice(message);
    }

    function onSubmit(event: React.SyntheticEvent) {
        event.preventDefault();
        const text = noticed.trim();
        flow.submit({
            interests: [...selected],
            noticed: text.length > 0 ? text : undefined,
            sessions,
            minutesPerSession: minutes,
        });
    }

    const { error, offer } = flow;
    const fields = error?.kind === "fields" ? error.fields : {};
    const formMessage =
        error?.kind === "limit"
            ? error.message
            : error?.kind === "unknown" || flow.createFailed
              ? genericMessage
              : undefined;

    if (offer) {
        const offerMessage = flow.offerError
            ? flow.offerError.kind === "limit"
                ? flow.offerError.message
                : genericMessage
            : flow.copyFailed || flow.createFailed
              ? genericMessage
              : undefined;
        return (
            <LibraryOfferCard
                offer={offer}
                pending={flow.busy}
                message={offerMessage}
                onTry={flow.tryIt}
                onMakeNew={flow.makeNewFromOffer}
            />
        );
    }

    return (
        <form
            onSubmit={onSubmit}
            className="flex flex-wrap items-start gap-6"
            noValidate
        >
            <div className="flex min-w-0 flex-[2_1_520px] flex-col gap-3">
                {interests.data ? (
                    <InterestChooser
                        all={interests.data}
                        selected={selected}
                        onToggle={onToggle}
                        onReplace={onReplace}
                    />
                ) : interests.isError ? (
                    <div
                        role="alert"
                        className="flex flex-col items-start gap-3"
                    >
                        <p className="text-warning">
                            We couldn&rsquo;t get the interests. Try again.
                        </p>
                        <button
                            type="button"
                            onClick={() => void interests.refetch()}
                            className="min-h-11 rounded-full border-2 border-input-border px-5 font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                        >
                            Try again
                        </button>
                    </div>
                ) : (
                    <p role="status" className="text-muted">
                        Getting interests…
                    </p>
                )}
                <p
                    role="status"
                    className={`min-h-5 text-sm ${notice === limitMessage ? "text-warning" : "text-muted"}`}
                >
                    {notice}
                </p>
                {fields.interests ? (
                    <p role="alert" className="text-sm text-warning">
                        {fields.interests}
                    </p>
                ) : null}
            </div>
            <aside className="flex min-w-0 flex-[1_1_320px] flex-col gap-[18px] rounded-card bg-surface p-6">
                <TextField
                    id="noticed"
                    label="Or something you noticed"
                    type="text"
                    value={noticed}
                    onChange={setNoticed}
                    maxLength={NOTICED_MAX_LENGTH}
                    placeholder="e.g. Our classroom gets really hot"
                    error={fields.noticed}
                />
                <TimeChoice
                    sessions={sessions}
                    minutes={minutes}
                    error={fields.time}
                    onSessions={setSessions}
                    onMinutes={setMinutes}
                />
                {formMessage ? <FormMessage>{formMessage}</FormMessage> : null}
                <button
                    type="submit"
                    disabled={
                        !canGenerate(selected, noticed) ||
                        flow.checking ||
                        flow.busy
                    }
                    className="h-[52px] rounded-full bg-accent px-7 text-base font-bold text-on-accent hover:bg-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent disabled:cursor-not-allowed disabled:opacity-60"
                >
                    {flow.checking || flow.busy
                        ? "Sending…"
                        : "Generate my project"}
                </button>
            </aside>
        </form>
    );
}
