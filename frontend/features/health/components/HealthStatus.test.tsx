import { render, screen } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { HealthStatus } from "./HealthStatus";

describe("HealthStatus", () => {
    it("shows healthy state with version and database", () => {
        render(
            <HealthStatus
                view={{
                    kind: "healthy",
                    version: "1.2.3",
                    database: "Healthy",
                }}
            />,
        );
        expect(
            screen.getByRole("heading", { name: "All good" }),
        ).toBeInTheDocument();
        expect(screen.getByRole("status")).toHaveTextContent("Healthy");
        expect(screen.getByText("1.2.3")).toBeInTheDocument();
        expect(screen.getByText("Database").nextSibling).toHaveTextContent(
            "Healthy",
        );
    });

    it("shows unhealthy state with the database down", () => {
        render(
            <HealthStatus
                view={{
                    kind: "unhealthy",
                    version: "1.2.3",
                    database: "Unhealthy",
                }}
            />,
        );
        expect(
            screen.getByRole("heading", { name: "Something is wrong" }),
        ).toBeInTheDocument();
        expect(screen.getByRole("status")).toHaveTextContent("Unhealthy");
        expect(screen.getByText("Database").nextSibling).toHaveTextContent(
            "Unhealthy",
        );
    });

    it("shows a friendly message when the API is unreachable", () => {
        render(<HealthStatus view={{ kind: "unreachable" }} />);
        expect(
            screen.getByRole("heading", { name: "We can't reach the app" }),
        ).toBeInTheDocument();
        expect(screen.getByRole("status")).toHaveTextContent("Not reachable");
        expect(screen.queryByText("Version")).not.toBeInTheDocument();
    });
});
