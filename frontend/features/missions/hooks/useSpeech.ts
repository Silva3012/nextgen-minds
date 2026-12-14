"use client";

import {
    useCallback,
    useEffect,
    useRef,
    useState,
    useSyncExternalStore,
} from "react";

const noSubscribe = () => () => {};
const hasSpeech = () =>
    typeof window !== "undefined" &&
    "speechSynthesis" in window &&
    typeof SpeechSynthesisUtterance !== "undefined";

/**
 * Read text aloud with the browser's own voice. `supported` is false on the server
 * and in browsers without speech, so the Listen button can hide itself.
 * Speech stops when the component using this hook goes away.
 */
export function useSpeech() {
    const supported = useSyncExternalStore(noSubscribe, hasSpeech, () => false);
    const [speaking, setSpeaking] = useState(false);
    const current = useRef<SpeechSynthesisUtterance | null>(null);

    const stop = useCallback(() => {
        current.current = null;
        if (hasSpeech()) window.speechSynthesis.cancel();
        setSpeaking(false);
    }, []);

    /** Starts from the beginning, also when something is already being read. */
    const speak = useCallback((text: string) => {
        if (!hasSpeech()) return;
        window.speechSynthesis.cancel();
        const utterance = new SpeechSynthesisUtterance(text);
        const finish = () => {
            // A cancelled older utterance must not switch off a newer one.
            if (current.current !== utterance) return;
            current.current = null;
            setSpeaking(false);
        };
        utterance.onend = finish;
        utterance.onerror = finish;
        current.current = utterance;
        setSpeaking(true);
        window.speechSynthesis.speak(utterance);
    }, []);

    // Not data fetching: only makes sure speech never outlives the component.
    useEffect(
        () => () => {
            if (hasSpeech()) window.speechSynthesis.cancel();
        },
        [],
    );

    return { supported, speaking, speak, stop };
}
