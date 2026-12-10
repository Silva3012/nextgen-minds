import { fireEvent, render } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { PinPad } from "./PinPad";

function setup(canSubmit: boolean) {
    const onSubmit = vi.fn();
    const onDigit = vi.fn();
    const view = render(
        <>
            <button type="button">Avatar</button>
            <PinPad
                onDigit={onDigit}
                onDelete={vi.fn()}
                onSubmit={onSubmit}
                canSubmit={canSubmit}
            />
        </>,
    );
    return { onSubmit, onDigit, view };
}

describe("PinPad keyboard", () => {
    it("submits on Enter when the PIN is complete, even from a focused button", () => {
        const { onSubmit, view } = setup(true);
        const avatar = view.getByText("Avatar");
        avatar.focus();
        const notCancelled = fireEvent.keyDown(avatar, { key: "Enter" });
        expect(onSubmit).toHaveBeenCalledTimes(1);
        expect(notCancelled).toBe(false);
    });

    it("leaves Enter alone when the PIN is not complete", () => {
        const { onSubmit, view } = setup(false);
        const notCancelled = fireEvent.keyDown(view.getByText("Avatar"), {
            key: "Enter",
        });
        expect(onSubmit).not.toHaveBeenCalled();
        expect(notCancelled).toBe(true);
    });

    it("adds the listener once, not on every render", () => {
        const add = vi.spyOn(window, "addEventListener");
        const { view } = setup(false);
        const before = add.mock.calls.filter((c) => c[0] === "keydown").length;
        view.rerender(
            <>
                <button type="button">Avatar</button>
                <PinPad
                    onDigit={vi.fn()}
                    onDelete={vi.fn()}
                    canSubmit={false}
                />
            </>,
        );
        const after = add.mock.calls.filter((c) => c[0] === "keydown").length;
        expect(after).toBe(before);
        add.mockRestore();
    });

    it("sends typed digits to the latest handler", () => {
        const { onDigit } = setup(false);
        fireEvent.keyDown(window, { key: "7" });
        expect(onDigit).toHaveBeenCalledWith("7");
    });
});
