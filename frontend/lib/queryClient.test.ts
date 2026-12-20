import { describe, expect, it } from "vitest";
import { createQueryClient, defaultStaleTimeMs } from "./queryClient";

describe("createQueryClient", () => {
    it("keeps fetched data fresh for 30 seconds by default", () => {
        const client = createQueryClient();

        expect(client.getDefaultOptions().queries?.staleTime).toBe(
            defaultStaleTimeMs,
        );
        expect(defaultStaleTimeMs).toBe(30_000);
    });
});
