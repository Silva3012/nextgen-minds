"use client";

import { useSpeech } from "../hooks/useSpeech";

/**
 * Reads the mission aloud. Give it `key={mission.key}` so the speech stops when the mission changes.
 * Hidden when the browser has no speech.
 */
export function ListenButton({ text }: Readonly<{ text: string }>) {
    const { supported, speaking, speak, stop } = useSpeech();
    if (!supported) return null;
    return (
        <button
            type="button"
            onClick={() => (speaking ? stop() : speak(text))}
            aria-pressed={speaking}
            className="flex h-[52px] items-center gap-3 self-start rounded-full bg-surface px-6 text-[15px] font-semibold text-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-accent"
        >
            <span aria-hidden="true" className="text-lg">
                {speaking ? "■" : "▶"}
            </span>
            {speaking ? "Stop listening" : "Listen to the steps"}
        </button>
    );
}
