import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { DeleteSection } from "./DeleteSection";

vi.mock("next/navigation", () => ({
    useRouter: () => ({ replace: vi.fn() }),
}));

function setup() {
    render(
        <QueryClientProvider client={new QueryClient()}>
            <DeleteSection />
        </QueryClientProvider>,
    );
}

describe("DeleteSection", () => {
    it("keeps the delete button off until both fields are filled", () => {
        setup();
        const button = screen.getByRole("button", {
            name: /delete my family/i,
        });
        expect(button).toBeDisabled();

        fireEvent.change(screen.getByLabelText("Your password"), {
            target: { value: "secret" },
        });
        expect(button).toBeDisabled();

        fireEvent.change(screen.getByLabelText(/type delete/i), {
            target: { value: "DELETE" },
        });
        expect(button).toBeEnabled();
    });

    it("shows what you type, without changing its case", () => {
        setup();
        const word = screen.getByLabelText(/type delete/i);
        fireEvent.change(word, { target: { value: "delete" } });
        expect(word).toHaveValue("delete");
        expect(word).toHaveAttribute("autocapitalize", "characters");
    });
});
