"use client";

import { useState } from "react";
import { minuteChoices, sessionChoices, timeSummary } from "../interests";

type TimeChoiceProps = {
    sessions: number;
    minutes: number;
    error?: string;
    onSessions: (value: number) => void;
    onMinutes: (value: number) => void;
};

const selectClass =
    "h-12 rounded-input border border-input-border bg-background px-3 text-[15px] text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent";

/** Shows "6 sessions · about 45 minutes each" with a Change button that reveals two selects. */
export function TimeChoice({
    sessions,
    minutes,
    error,
    onSessions,
    onMinutes,
}: TimeChoiceProps) {
    const [open, setOpen] = useState(false);
    return (
        <div className="flex flex-col gap-3">
            <p className="text-sm text-muted">
                {timeSummary(sessions, minutes)}
                {" · "}
                <button
                    type="button"
                    aria-expanded={open}
                    aria-controls="time-choices"
                    onClick={() => setOpen((o) => !o)}
                    className="inline-flex min-h-11 items-center font-semibold text-accent hover:text-accent-hover focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
                >
                    Change
                </button>
            </p>
            {open ? (
                <div id="time-choices" className="flex flex-wrap gap-4">
                    <div className="flex flex-col gap-1.5">
                        <label
                            htmlFor="sessions"
                            className="text-sm font-semibold"
                        >
                            How many sessions?
                        </label>
                        <select
                            id="sessions"
                            value={sessions}
                            onChange={(e) => onSessions(Number(e.target.value))}
                            className={selectClass}
                        >
                            {sessionChoices.map((n) => (
                                <option key={n} value={n}>
                                    {n}
                                </option>
                            ))}
                        </select>
                    </div>
                    <div className="flex flex-col gap-1.5">
                        <label
                            htmlFor="minutes"
                            className="text-sm font-semibold"
                        >
                            Minutes each
                        </label>
                        <select
                            id="minutes"
                            value={minutes}
                            onChange={(e) => onMinutes(Number(e.target.value))}
                            className={selectClass}
                        >
                            {minuteChoices.map((n) => (
                                <option key={n} value={n}>
                                    {n}
                                </option>
                            ))}
                        </select>
                    </div>
                </div>
            ) : null}
            {error ? (
                <p role="alert" className="text-sm text-warning">
                    {error}
                </p>
            ) : null}
        </div>
    );
}
