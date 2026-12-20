import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { PageSkeleton } from "./PageSkeleton";

describe("PageSkeleton", () => {
    it("tells screen readers what is loading", () => {
        render(<PageSkeleton label="Getting your projects" />);

        expect(screen.getByRole("status")).toHaveTextContent(
            "Getting your projects",
        );
    });
});
