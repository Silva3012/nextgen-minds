import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { useVoiceRecorder } from "./useVoiceRecorder";

class FakeRecorder {
    static supported = ["audio/webm;codecs=opus", "audio/webm"];
    static last: FakeRecorder | undefined;
    static isTypeSupported = (t: string) => FakeRecorder.supported.includes(t);
    state: "inactive" | "recording" = "inactive";
    mimeType: string;
    ondataavailable: ((e: { data: Blob }) => void) | null = null;
    onstop: (() => void) | null = null;
    constructor(
        readonly stream: MediaStream,
        options: { mimeType?: string },
    ) {
        this.mimeType = options.mimeType ?? "";
        FakeRecorder.last = this;
    }
    start() {
        this.state = "recording";
    }
    stop() {
        this.state = "inactive";
        this.ondataavailable?.({
            data: new Blob(["abc"], { type: this.mimeType }),
        });
        this.onstop?.();
    }
}

const stopTrack = vi.fn();
const fakeStream = {
    getTracks: () => [{ stop: stopTrack }],
} as unknown as MediaStream;

beforeEach(() => {
    vi.useFakeTimers();
    stopTrack.mockClear();
    FakeRecorder.last = undefined;
    vi.stubGlobal("MediaRecorder", FakeRecorder);
    Object.defineProperty(navigator, "mediaDevices", {
        configurable: true,
        value: { getUserMedia: vi.fn().mockResolvedValue(fakeStream) },
    });
    URL.createObjectURL = vi.fn(() => "blob:fake");
    URL.revokeObjectURL = vi.fn();
});

afterEach(() => {
    vi.useRealTimers();
    vi.unstubAllGlobals();
});

describe("useVoiceRecorder", () => {
    it("is not supported when MediaRecorder is missing", () => {
        vi.unstubAllGlobals();
        vi.stubGlobal("MediaRecorder", undefined);
        const { result } = renderHook(() => useVoiceRecorder());
        expect(result.current.supported).toBe(false);
    });

    it("records, then hands back a plain content type and stops the tracks", async () => {
        const { result } = renderHook(() => useVoiceRecorder());
        expect(result.current.supported).toBe(true);
        await act(async () => result.current.start());
        expect(result.current.state).toBe("recording");
        act(() => result.current.stop());
        expect(result.current.state).toBe("recorded");
        expect(result.current.recording?.contentType).toBe("audio/webm");
        expect(stopTrack).toHaveBeenCalled();
    });

    it("stops by itself after 60 seconds", async () => {
        const { result } = renderHook(() => useVoiceRecorder());
        await act(async () => result.current.start());
        act(() => {
            vi.advanceTimersByTime(61_000);
        });
        expect(result.current.state).toBe("recorded");
    });

    it("discard goes back to idle", async () => {
        const { result } = renderHook(() => useVoiceRecorder());
        await act(async () => result.current.start());
        act(() => result.current.stop());
        act(() => result.current.discard());
        expect(result.current.state).toBe("idle");
        expect(result.current.recording).toBeNull();
    });

    it("stops the tracks when the child leaves mid-recording", async () => {
        const { result, unmount } = renderHook(() => useVoiceRecorder());
        await act(async () => result.current.start());
        unmount();
        expect(stopTrack).toHaveBeenCalled();
    });

    it("stops the tracks when the recorder cannot be made", async () => {
        const Broken = Object.assign(
            vi.fn(() => {
                throw new Error("nope");
            }),
            { isTypeSupported: FakeRecorder.isTypeSupported },
        );
        vi.stubGlobal("MediaRecorder", Broken);
        const { result } = renderHook(() => useVoiceRecorder());
        await act(async () => result.current.start());
        expect(stopTrack).toHaveBeenCalled();
        expect(result.current.problem).toBe("failed");
    });

    it("stops the tracks when the child leaves while the microphone is being asked for", async () => {
        let grant: (stream: MediaStream) => void = () => undefined;
        Object.defineProperty(navigator, "mediaDevices", {
            configurable: true,
            value: {
                getUserMedia: vi.fn(
                    () =>
                        new Promise<MediaStream>((resolve) => {
                            grant = resolve;
                        }),
                ),
            },
        });
        const { result, unmount } = renderHook(() => useVoiceRecorder());
        let started: Promise<void> = Promise.resolve();
        act(() => {
            started = result.current.start();
        });
        unmount();
        await act(async () => {
            grant(fakeStream);
            await started;
        });
        expect(stopTrack).toHaveBeenCalled();
        expect(FakeRecorder.last).toBeUndefined();
    });

    it("says so when the microphone is refused", async () => {
        Object.defineProperty(navigator, "mediaDevices", {
            configurable: true,
            value: {
                getUserMedia: vi
                    .fn()
                    .mockRejectedValue(
                        new DOMException("no", "NotAllowedError"),
                    ),
            },
        });
        const { result } = renderHook(() => useVoiceRecorder());
        await act(async () => result.current.start());
        expect(result.current.problem).toBe("denied");
        expect(result.current.state).toBe("idle");
    });
});
