import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { useSpeech } from "./useSpeech";

class FakeUtterance {
    onend: (() => void) | null = null;
    onerror: (() => void) | null = null;
    constructor(public text: string) {}
}

const synth = { speak: vi.fn(), cancel: vi.fn() };

describe("useSpeech", () => {
    beforeEach(() => {
        synth.speak.mockClear();
        synth.cancel.mockClear();
        vi.stubGlobal("SpeechSynthesisUtterance", FakeUtterance);
        vi.stubGlobal("speechSynthesis", synth);
    });
    afterEach(() => vi.unstubAllGlobals());

    it("is supported when the browser has speech", () => {
        const { result } = renderHook(() => useSpeech());
        expect(result.current.supported).toBe(true);
    });

    it("is not supported without speech", () => {
        vi.unstubAllGlobals();
        const { result } = renderHook(() => useSpeech());
        expect(result.current.supported).toBe(false);
    });

    it("speaks, then stops when the reading ends", () => {
        const { result } = renderHook(() => useSpeech());
        act(() => result.current.speak("Hello"));
        expect(result.current.speaking).toBe(true);
        const utterance = synth.speak.mock.calls[0]?.[0] as FakeUtterance;
        expect(utterance.text).toBe("Hello");
        act(() => utterance.onend?.());
        expect(result.current.speaking).toBe(false);
    });

    it("stop cancels the speech", () => {
        const { result } = renderHook(() => useSpeech());
        act(() => result.current.speak("Hello"));
        act(() => result.current.stop());
        expect(synth.cancel).toHaveBeenCalled();
        expect(result.current.speaking).toBe(false);
    });

    it("restart: an old reading ending does not switch off the new one", () => {
        const { result } = renderHook(() => useSpeech());
        act(() => result.current.speak("One"));
        const first = synth.speak.mock.calls[0]?.[0] as FakeUtterance;
        act(() => result.current.speak("Two"));
        act(() => first.onerror?.());
        expect(result.current.speaking).toBe(true);
    });

    it("cancels the speech when the component goes away", () => {
        const { result, unmount } = renderHook(() => useSpeech());
        act(() => result.current.speak("Hello"));
        synth.cancel.mockClear();
        unmount();
        expect(synth.cancel).toHaveBeenCalled();
    });
});
